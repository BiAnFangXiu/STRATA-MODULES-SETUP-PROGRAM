using System;
using System.Diagnostics;
using System.IO;
using System.Management;
using System.Net;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

[assembly: CompilationRelaxations(8)]
[assembly: RuntimeCompatibility(WrapNonExceptionThrows = true)]
[assembly: AssemblyVersion("0.0.0.0")]
internal struct MEMORYSTATUSEX
{
	public uint dwLength;

	public uint dwMemoryLoad;

	public ulong ullTotalPhys;

	public ulong ullAvailPhys;

	public ulong ullTotalPageFile;

	public ulong ullAvailPageFile;

	public ulong ullTotalVirtual;

	public ulong ullAvailVirtual;

	public ulong ullAvailExtendedVirtual;
}
internal static class Program
{
	private const string ApiKey = "strata-local-2026";

	private static readonly string[] Urls = new string[4] { "http://127.0.0.1:8084", "http://127.0.0.1:8085", "http://127.0.0.1:8086", "http://127.0.0.1:8080" };

	[DllImport("kernel32.dll", SetLastError = true)]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX lpBuffer);

	private static int Main(string[] args)
	{
		bool noPause = false;
		bool flag = false;
		foreach (string text in args)
		{
			if (text == "--no-pause")
			{
				noPause = true;
			}
			else if (text == "--dry-run")
			{
				flag = true;
			}
		}
		try
		{
			Console.OutputEncoding = Encoding.UTF8;
		}
		catch
		{
		}
		try
		{
			Console.Title = "Strata - 卸载模型";
		}
		catch
		{
		}
		Line();
		Console.WriteLine("  Strata 本地模型 - 卸载（停止模型，释放显存/内存）");
		Console.WriteLine("  只停止正在运行的模型进程，不删除程序、模型文件与 DSH 配置。");
		Console.WriteLine("  顺序：先请引擎自己 /unload 退出（释放 CUDA 上下文），再停止剩余进程。");
		Line();
		Console.WriteLine();
		if (flag)
		{
			DryRunReport();
			return Done(0, noPause);
		}
		UnloadEngines();
		int num = 0;
		num += KillModelWindows();
		num += KillPythonServers();
		if (num + KillStrataEngine() == 0)
		{
			Console.WriteLine("[信息] 没有发现运行中的 Strata 模型进程。");
			if (AnyHealth() != null)
			{
				Console.WriteLine("[提示] 但 8080/8084/8085/8086 仍有响应，可能被其他程序占用，请检查。");
				return Done(1, noPause);
			}
			Console.WriteLine("  显存与内存未被该模型占用，无需卸载。");
			PrintGpu();
			return Done(0, noPause);
		}
		Stopwatch stopwatch = Stopwatch.StartNew();
		while (stopwatch.Elapsed.TotalSeconds < 30.0)
		{
			Thread.Sleep(1000);
			if (!AnyAlive())
			{
				break;
			}
		}
		bool flag2 = AnyAlive();
		Console.WriteLine();
		if (flag2)
		{
			Console.WriteLine("[警告] 还有进程未退出，请稍后再试一次（或重启 DSH 后重试）。");
		}
		else
		{
			Console.WriteLine("[完成] 模型已卸载：GPU 显存与系统内存已释放。");
		}
		PrintGpu();
		Console.WriteLine();
		Console.WriteLine("重新启动：双击桌面「Strata启动模型.exe」。");
		return Done(flag2 ? 1 : 0, noPause);
	}

	private static void Line()
	{
		Console.WriteLine("==============================================================");
	}

	private static int KillModelWindows()
	{
		int num = 0;
		try
		{
			ManagementObjectSearcher managementObjectSearcher = new ManagementObjectSearcher("SELECT ProcessId, CommandLine FROM Win32_Process WHERE Name='cmd.exe'");
			foreach (ManagementObject item in managementObjectSearcher.Get())
			{
				string text = Convert.ToString(item["CommandLine"]);
				if (text != null && (text.IndexOf("run-iq2_xs.bat", StringComparison.OrdinalIgnoreCase) >= 0 || text.IndexOf("run-qwen36", StringComparison.OrdinalIgnoreCase) >= 0 || text.IndexOf("run-qwen4", StringComparison.OrdinalIgnoreCase) >= 0 || text.IndexOf("run-deepseek", StringComparison.OrdinalIgnoreCase) >= 0))
				{
					int num2 = Convert.ToInt32(item["ProcessId"]);
					Run("taskkill", "/F /T /PID " + num2);
					num++;
					Console.WriteLine("  已关闭模型窗口 (cmd PID " + num2 + ")");
				}
			}
		}
		catch (Exception ex)
		{
			Console.WriteLine("  (窗口枚举失败: " + ex.Message + ")");
		}
		return num;
	}

	private static int KillPythonServers()
	{
		int num = 0;
		try
		{
			ManagementObjectSearcher managementObjectSearcher = new ManagementObjectSearcher("SELECT ProcessId, CommandLine FROM Win32_Process WHERE Name='python.exe'");
			foreach (ManagementObject item in managementObjectSearcher.Get())
			{
				string text = Convert.ToString(item["CommandLine"]);
				if (text == null || text.IndexOf("C:\\Strata\\serve\\server.py", StringComparison.OrdinalIgnoreCase) < 0)
				{
					continue;
				}
				int processId = Convert.ToInt32(item["ProcessId"]);
				try
				{
					Process processById = Process.GetProcessById(processId);
					if (TryStop(processById, "server.py"))
					{
						num++;
					}
				}
				catch (ArgumentException)
				{
				}
				catch (Exception ex2)
				{
					Console.WriteLine("  停止 server.py 失败: " + ex2.Message);
				}
			}
		}
		catch (Exception ex3)
		{
			Console.WriteLine("  (进程枚举失败: " + ex3.Message + ")");
		}
		return num;
	}

	private static int KillStrataEngine()
	{
		int num = 0;
		Process[] processesByName = Process.GetProcessesByName("strata-vision");
		foreach (Process p in processesByName)
		{
			if (TryStop(p, "strata-vision.exe"))
			{
				num++;
			}
		}
		Process[] processesByName2 = Process.GetProcessesByName("strata");
		foreach (Process process in processesByName2)
		{
			string text = "";
			try
			{
				text = process.MainModule.FileName;
			}
			catch
			{
			}
			if ((text.Length == 0 || text.IndexOf("C:\\Strata", StringComparison.OrdinalIgnoreCase) >= 0) && TryStop(process, "strata.exe"))
			{
				num++;
			}
		}
		Process[] processesByName3 = Process.GetProcessesByName("strata-dsv41");
		foreach (Process process2 in processesByName3)
		{
			string text2 = "";
			try
			{
				text2 = process2.MainModule.FileName;
			}
			catch
			{
			}
			if ((text2.Length == 0 || text2.IndexOf("C:\\Strata\\engine-dsv41", StringComparison.OrdinalIgnoreCase) >= 0) && TryStop(process2, "strata-dsv41.exe"))
			{
				num++;
			}
		}
		return num;
	}

	private static bool TryStop(Process p, string label)
	{
		try
		{
			if (p.HasExited)
			{
				return false;
			}
			p.Kill();
			bool flag = p.WaitForExit(8000);
			Console.WriteLine("  " + (flag ? "已停止 " : "已请求停止 ") + label + " (PID " + p.Id + ")");
			return true;
		}
		catch (Exception ex)
		{
			try
			{
				if (p.HasExited)
				{
					return false;
				}
			}
			catch
			{
			}
			Console.WriteLine("  已请求停止 " + label + " (PID " + p.Id + ")，等待系统退出：" + ex.Message);
			return true;
		}
	}

	private static bool AnyAlive()
	{
		if (AnyHealth() != null)
		{
			return true;
		}
		Process[] processesByName = Process.GetProcessesByName("strata-vision");
		foreach (Process process in processesByName)
		{
			string text = "";
			try
			{
				text = process.MainModule.FileName;
			}
			catch
			{
			}
			if (text.Length == 0 || text.IndexOf("C:\\Strata", StringComparison.OrdinalIgnoreCase) >= 0)
			{
				return true;
			}
		}
		Process[] processesByName2 = Process.GetProcessesByName("strata");
		foreach (Process process2 in processesByName2)
		{
			string text2 = "";
			try
			{
				text2 = process2.MainModule.FileName;
			}
			catch
			{
			}
			if (text2.Length == 0 || text2.IndexOf("C:\\Strata", StringComparison.OrdinalIgnoreCase) >= 0)
			{
				return true;
			}
		}
		Process[] processesByName3 = Process.GetProcessesByName("strata-dsv41");
		foreach (Process process3 in processesByName3)
		{
			string text3 = "";
			try
			{
				text3 = process3.MainModule.FileName;
			}
			catch
			{
			}
			if (text3.Length == 0 || text3.IndexOf("C:\\Strata\\engine-dsv41", StringComparison.OrdinalIgnoreCase) >= 0)
			{
				return true;
			}
		}
		try
		{
			ManagementObjectSearcher managementObjectSearcher = new ManagementObjectSearcher("SELECT ProcessId, CommandLine FROM Win32_Process WHERE Name='python.exe'");
			foreach (ManagementObject item in managementObjectSearcher.Get())
			{
				string text4 = Convert.ToString(item["CommandLine"]);
				if (text4 != null && text4.IndexOf("C:\\Strata\\serve\\server.py", StringComparison.OrdinalIgnoreCase) >= 0)
				{
					return true;
				}
			}
		}
		catch
		{
		}
		return false;
	}

	private static string AnyHealth()
	{
		string[] urls = Urls;
		foreach (string baseUrl in urls)
		{
			string text = Health(baseUrl);
			if (text != null)
			{
				return text;
			}
		}
		return null;
	}

	private static string Health(string baseUrl)
	{
		try
		{
			HttpWebRequest httpWebRequest = (HttpWebRequest)WebRequest.Create(baseUrl + "/health");
			httpWebRequest.Timeout = 3000;
			httpWebRequest.ReadWriteTimeout = 3000;
			httpWebRequest.Headers["Authorization"] = "Bearer strata-local-2026";
			using HttpWebResponse httpWebResponse = (HttpWebResponse)httpWebRequest.GetResponse();
			using StreamReader streamReader = new StreamReader(httpWebResponse.GetResponseStream(), Encoding.UTF8);
			string text = streamReader.ReadToEnd();
			if (text.IndexOf("\"service\": \"strata\"", StringComparison.OrdinalIgnoreCase) < 0 && text.IndexOf("\"service\":\"strata\"", StringComparison.OrdinalIgnoreCase) < 0)
			{
				return null;
			}
			return "up";
		}
		catch
		{
			return null;
		}
	}

	private static void PrintGpu()
	{
		Console.WriteLine();
		Console.WriteLine("当前 GPU 占用：");
		Console.Write(Run("nvidia-smi", "--query-gpu=index,name,memory.used,memory.total --format=csv"));
		Console.WriteLine();
		MEMORYSTATUSEX lpBuffer = new MEMORYSTATUSEX
		{
			dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX))
		};
		if (GlobalMemoryStatusEx(ref lpBuffer))
		{
			Console.WriteLine("当前可用物理内存: " + lpBuffer.ullAvailPhys / 1024 / 1024 / 1024 + " GB");
		}
	}

	private static string Run(string file, string args)
	{
		try
		{
			ProcessStartInfo processStartInfo = new ProcessStartInfo(file, args);
			processStartInfo.UseShellExecute = false;
			processStartInfo.RedirectStandardOutput = true;
			processStartInfo.CreateNoWindow = true;
			using Process process = Process.Start(processStartInfo);
			string result = process.StandardOutput.ReadToEnd();
			process.WaitForExit(10000);
			return result;
		}
		catch (Exception ex)
		{
			return "(无法运行 " + file + ": " + ex.Message + ")\n";
		}
	}

	private static void UnloadEngines()
	{
		bool flag = false;
		string[] urls = Urls;
		foreach (string text in urls)
		{
			try
			{
				HttpWebRequest httpWebRequest = (HttpWebRequest)WebRequest.Create(text + "/unload?wait=1");
				httpWebRequest.Method = "POST";
				httpWebRequest.ContentType = "application/json";
				httpWebRequest.Timeout = 180000;
				httpWebRequest.ReadWriteTimeout = 180000;
				httpWebRequest.Headers["Authorization"] = "Bearer strata-local-2026";
				byte[] bytes = Encoding.UTF8.GetBytes("{}");
				httpWebRequest.ContentLength = bytes.Length;
				using (Stream stream = httpWebRequest.GetRequestStream())
				{
					stream.Write(bytes, 0, bytes.Length);
				}
				using ((HttpWebResponse)httpWebRequest.GetResponse())
				{
				}
				Console.WriteLine("  已请求 " + text + " 的引擎自行卸载（/unload?wait=1）");
				flag = true;
			}
			catch
			{
			}
		}
		if (flag)
		{
			Thread.Sleep(1500);
		}
	}

	private static void DryRunReport()
	{
		Console.WriteLine("[dry-run] 只列出会被停止的进程，不做任何改动。");
		int num = 0;
		try
		{
			ManagementObjectSearcher managementObjectSearcher = new ManagementObjectSearcher("SELECT ProcessId, CommandLine FROM Win32_Process WHERE Name='cmd.exe'");
			foreach (ManagementObject item in managementObjectSearcher.Get())
			{
				string text = Convert.ToString(item["CommandLine"]);
				if (text != null && (text.IndexOf("run-iq2_xs.bat", StringComparison.OrdinalIgnoreCase) >= 0 || text.IndexOf("run-qwen36", StringComparison.OrdinalIgnoreCase) >= 0 || text.IndexOf("run-qwen4", StringComparison.OrdinalIgnoreCase) >= 0 || text.IndexOf("run-deepseek", StringComparison.OrdinalIgnoreCase) >= 0))
				{
					Console.WriteLine(string.Concat("  会关闭模型窗口: cmd PID ", item["ProcessId"], "  ", Shorten(text)));
					num++;
				}
			}
		}
		catch (Exception ex)
		{
			Console.WriteLine("  (窗口枚举失败: " + ex.Message + ")");
		}
		try
		{
			ManagementObjectSearcher managementObjectSearcher2 = new ManagementObjectSearcher("SELECT ProcessId, CommandLine FROM Win32_Process WHERE Name='python.exe'");
			foreach (ManagementObject item2 in managementObjectSearcher2.Get())
			{
				string text2 = Convert.ToString(item2["CommandLine"]);
				if (text2 != null && text2.IndexOf("C:\\Strata\\serve\\server.py", StringComparison.OrdinalIgnoreCase) >= 0)
				{
					Console.WriteLine("  会停止 server.py: PID " + item2["ProcessId"]);
					num++;
				}
			}
		}
		catch
		{
		}
		string[] array = new string[3] { "strata-vision", "strata", "strata-dsv41" };
		foreach (string text3 in array)
		{
			Process[] processesByName = Process.GetProcessesByName(text3);
			foreach (Process process in processesByName)
			{
				string text4 = "";
				try
				{
					text4 = process.MainModule.FileName;
				}
				catch
				{
				}
				if (text4.Length == 0 || text4.IndexOf("C:\\Strata", StringComparison.OrdinalIgnoreCase) >= 0)
				{
					Console.WriteLine("  会停止 " + text3 + ".exe: PID " + process.Id + "  " + text4);
					num++;
				}
			}
		}
		Console.WriteLine();
		if (num == 0)
		{
			Console.WriteLine("[dry-run] 当前没有需要停止的 Strata 模型进程。");
		}
		else
		{
			Console.WriteLine("[dry-run] 合计 " + num + " 个进程/窗口会被停止（真正运行时会先 /unload 再停）。");
		}
		PrintGpu();
	}

	private static string Shorten(string s)
	{
		s = s ?? "";
		if (s.Length > 110)
		{
			return s.Substring(0, 107) + "...";
		}
		return s;
	}

	private static int Done(int code, bool noPause)
	{
		Console.WriteLine();
		Console.WriteLine("--------------------------------------------------------------");
		if (!noPause)
		{
			Console.WriteLine("按任意键关闭此窗口 ...");
			try
			{
				Console.ReadKey(intercept: true);
			}
			catch
			{
			}
		}
		return code;
	}
}
