using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Management;
using System.Net;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;

[assembly: CompilationRelaxations(8)]
[assembly: RuntimeCompatibility(WrapNonExceptionThrows = true)]
[assembly: AssemblyVersion("0.0.0.0")]
internal sealed class ModelDef
{
	public string Key;

	public string Title;

	public string Bat;

	public string Port;

	public string Context;

	public string DshRoute;

	public string ModelFile;

	public string LogFile;

	public string Note;

	public bool Disabled;

	public string HealthUrl()
	{
		return "http://127.0.0.1:" + Port + "/health";
	}

	public string BaseUrl()
	{
		return "http://127.0.0.1:" + Port + "/v1";
	}
}
internal static class Program
{
	private const string ApiKey = "strata-local-2026";

	private static readonly ModelDef Flash = new ModelDef
	{
		Key = "flash",
		Title = "Qwen3.8-Flash-Next IQ2_XS | 1×V100 单卡 | 256K 上下文 | 主力（可看图）",
		Bat = "C:\\Strata\\run-iq2_xs.bat",
		Port = "8084",
		Context = "262144",
		DshRoute = "stratamodule -> Strata Qwen3.8-Flash-Next IQ2_XS (V100 单卡, 256K)",
		ModelFile = "I:\\Strata-data\\models\\IQ2_XS\\Qwen3.8-Flash-Next-GSQ-RCO-IQ2_XS-00001-of-00002.gguf",
		LogFile = "C:\\Strata\\strata-iq2_xs.log",
		Note = "默认思考等级 medium；视觉编码器已开启（mmproj-F16），可在 DSH 里发图片；模型与专家包都在 I 盘（NVMe）。"
	};

	private static readonly ModelDef Q36 = new ModelDef
	{
		Key = "iq4xs",
		Title = "Qwen4-35B-A3B UD-IQ4_XS | 1×V100 单卡 | 256K 上下文 | 4-bit 日常档（可看图）",
		Bat = "C:\\Strata\\run-qwen4-iq4xs.bat",
		Port = "8085",
		Context = "262144",
		DshRoute = "strata-qwen36 -> Strata Qwen4-35B-A3B UD-IQ4_XS (V100 单卡, 256K)",
		ModelFile = "I:\\Strata-data\\models\\Qwen4-35B-A3B-IQ4_XS\\Qwen4-35B-A3B-UD-IQ4_XS-00001-of-00002.gguf",
		LogFile = "C:\\Strata\\strata-qwen4-iq4xs.log",
		Note = "模型与专家包都在 I:\\Strata-data（D 盘卷已不在）；Qwen4-35B-A3B 的 4-bit 动态量化（UD-IQ4_XS，20.5 GB 权重 + 11.5 GB n-gram 分片）；上下文 256K（压缩触发点 80% = 209,715；思考 26,214 / 回答 26,214）；KV 用 q4_0 压缩 + 每层 32,768 格流式驻留（整份 K/V 在 pinned RAM）；对话快照缓存 8 GiB 全内存、SSD tier 关闭；视觉开启（0.1.73 自研读图器，CPU）；引擎 C:\\Strata\\engine-qwen4-v173（q4_lite 几何 + 本地补的 IQ2/IQ1 down 内核），pack 在 I:\\Strata-data\\packs\\qwen4-iq4xs-v173；与 8086 的 IQ3_XXS 共用一块 V100，二选一运行。旧 Qwen3.6 已移到 I:\\Strata-data\\models\\Qwen3.6-35B-A3B。",
		Disabled = false
	};

	private static readonly ModelDef Qwen4 = new ModelDef
	{
		Key = "iq3xxs",
		Title = "Qwen4-35B-A3B GSQ-RCO IQ3_XXS | 1×V100 单卡 | 256K 上下文 | 新一代 Qwen4（可看图）",
		Bat = "C:\\Strata\\run-qwen4-iq3xxs.bat",
		Port = "8086",
		Context = "262144",
		DshRoute = "strata-qwen4 -> Strata Qwen4-35B-A3B GSQ-RCO IQ3_XXS (V100 单卡, 256K)",
		ModelFile = "D:\\Strata-data\\models\\Qwen4-35B-A3B-IQ3_XXS\\Qwen4-35B-A3B-GSQ-RCO-IQ3_XXS-00001-of-00002.gguf",
		LogFile = "C:\\Strata\\strata-qwen4-iq3xxs.log",
		Disabled = true,
		Note = "[2026-12-11：D 盘卷消失，模型文件随之丢失；要恢复 8086 的 strata-qwen4 路由需重新下载 GSQ-RCO IQ3_XXS + 重建 pack] 35B 专家 / 3B 激活 + 20B n-gram 表（分片 2 = Q8_0 n-gram，--ple-gguf，按需从 D 盘 SSD 读，不进内存）；上下文 256K（压缩点 80% = 209,715；剩下 52,429 平分成思考 26,214 / 回答 26,214）；KV 放在内存：整份 K/V 常驻 pinned RAM，显存每层只留 20,480 格，腾出的显存给专家缓存；视觉编码器已开启（0.1.73 自研读图器，1.7 MB，CPU 读图）；思考等级 reasoning_effort = high（模板只认 xhigh/high/low/off）；工具调用是 XML 形式，服务端转成标准 tool_calls。引擎：C:\\Strata\\engine-qwen4-v173（上游 main 的 PR #7807 合并树 + PR #7795，-DSTRATA_GEOMETRY=q4_lite，0.1.73），与主力 engine-cuda12 互不影响；pack 在 D:\\Strata-data\\packs\\qwen4-iq3xxs-v173。旧 UD-Q4_K_M 已移到 I:\\Strata-data\\models\\Qwen4-35B-A3B（配置 strata-qwen4-q4km.json 仍可用，端口同为 8086，二选一）。"
	};

	private static readonly ModelDef FlashQ3 = new ModelDef
	{
		Key = "q3",
		Title = "Qwen3.8-Flash-Next IQ3_XXS | 已停用 | 256K | 可看图",
		Bat = "C:\\Strata\\run-iq3_xxs.bat",
		Port = "8083",
		Context = "262144",
		DshRoute = "stratamodule-q3 -> Strata Qwen3.8-Flash-Next IQ3_XXS (已停用)",
		ModelFile = "D:\\Strata-data\\models\\IQ3_XXS\\Qwen3.8-Flash-Next-GSQ-RCO-IQ3_XXS-00001-of-00002.gguf",
		LogFile = "C:\\Strata\\strata-iq3_xxs.log",
		Note = "2026-12-02 停用：IQ3_XXS 已从 D 盘移除，仅保留此定义与 C:\\Strata\\strata-iq3_xxs.json 备查。",
		Disabled = true
	};

	private static readonly ModelDef Dsv41 = new ModelDef
	{
		Key = "dsv41",
		Title = "DeepSeek-V4.1-Flash-1017 IQ2_XS | STRATA 版 | 2×V100 | 256K | 视觉 + MTP",
		Bat = "C:\\Strata\\run-deepseek-v4.1-flash-ist-das-2.25bpw.bat",
		Port = "8080",
		Context = "262144",
		DshRoute = "strata-dsv41 -> Strata Deepseek-v4.1-Flash-1017 (2xV100, 256K, 视觉)",
		ModelFile = "I:\\Strata-data\\models\\deepseek-v4.1-flash-IST-DAS-2.25bpw\\DeepSeek-V4.1-Flash-1017-GSQ-RCO-IQ2_XS-00001-of-00004.gguf",
		LogFile = "C:\\Strata\\strata-deepseek-v4.1-flash-ist-das-2.25bpw.log",
		Note = "官方 Strata 版 DeepSeek-V4.1-Flash（155 GB 模型 + 111 GB Engram），256K 上下文、视觉（内置 vision tower：显存 318 MiB + 主机内存约 1 GB）、MTP/DSpark 草稿；DSH 侧 256K 窗口、85% 压缩、思考上限 8%（20971 tokens）；约 2-7 tok/s，与 Qwen 共用显存/内存，不能同时运行。2026-12-02 停用：只剩 1 张 V100，--tp 2 的双卡配置起不来；C:\\Strata\\strata-deepseek-v4.1-flash-ist-das-2.25bpw.json 原样保留。",
		Disabled = true
	};

	private static readonly ModelDef[] All = new ModelDef[5] { Flash, Q36, Qwen4, FlashQ3, Dsv41 };

	private static ModelDef[] Options()
	{
		List<ModelDef> list = new List<ModelDef>();
		ModelDef[] all = All;
		foreach (ModelDef modelDef in all)
		{
			if (!modelDef.Disabled)
			{
				list.Add(modelDef);
			}
		}
		return list.ToArray();
	}

	private static int Main(string[] args)
	{
		bool noPause = false;
		bool yes = false;
		string want = null;
		foreach (string text in args)
		{
			if (text == "--no-pause")
			{
				noPause = true;
			}
			else if (text == "--yes")
			{
				yes = true;
			}
			else if (text.StartsWith("--model="))
			{
				want = text.Substring(8).Trim().ToLower();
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
			Console.Title = "Strata - 启动模型";
		}
		catch
		{
		}
		Line();
		Console.WriteLine("  Strata 本地模型 - 启动 / 切换");
		Console.WriteLine("  本地模型共用同一块 V100 的显存与内存，同一时间只能运行一个。");
		Line();
		Console.WriteLine();
		ModelDef modelDef = null;
		ModelDef[] array = Options();
		ModelDef[] array2 = array;
		foreach (ModelDef modelDef2 in array2)
		{
			bool flag = Health(modelDef2) != null;
			if (flag && modelDef == null)
			{
				modelDef = modelDef2;
			}
			Console.WriteLine("  " + (flag ? "[运行中] " : "[未运行] ") + modelDef2.Title);
			Console.WriteLine("           " + modelDef2.BaseUrl() + "    DSH: " + modelDef2.DshRoute);
		}
		Console.WriteLine();
		Console.WriteLine("  （Qwen3.8-Flash-Next IQ3_XXS 与 DeepSeek-V4.1-Flash 已停用：配置保留，启动器不再提供这两个选项。）");
		Console.WriteLine("  （Qwen4-35B-A3B 用独立引擎 engine-qwen4-v173（q4_lite 几何），与其余模型共用同一块 V100，仍只能同时跑一个。）");
		Console.WriteLine();
		ModelDef modelDef3 = Resolve(want, modelDef, yes, noPause);
		if (modelDef3 == null)
		{
			return Done(0, noPause);
		}
		if (modelDef != null && modelDef.Key == modelDef3.Key)
		{
			Console.WriteLine();
			Console.WriteLine("[就绪] " + modelDef3.Title + " 已经在运行，无需重复启动。");
			PrintReady(modelDef3, 0);
			return Done(0, noPause);
		}
		if (!File.Exists(modelDef3.Bat) || !File.Exists(modelDef3.ModelFile))
		{
			Console.WriteLine();
			Console.WriteLine("[错误] 安装文件不完整，无法启动 " + modelDef3.Title);
			if (!File.Exists(modelDef3.Bat))
			{
				Console.WriteLine("  缺少: " + modelDef3.Bat);
			}
			if (!File.Exists(modelDef3.ModelFile))
			{
				Console.WriteLine("  缺少: " + modelDef3.ModelFile);
			}
			return Done(1, noPause);
		}
		Console.WriteLine();
		if (WindowCount(modelDef3.Bat) > 0)
		{
			Console.WriteLine("[等待] 检测到 " + modelDef3.Title + " 正在加载，不重复启动。");
		}
		else
		{
			int num = StopAllModels();
			if (num > 0)
			{
				Console.WriteLine();
			}
			Console.WriteLine("正在启动 " + modelDef3.Title + "（会打开一个显示加载进度的窗口）...");
			Console.WriteLine("提示：加载需要 1-6 分钟，期间机器可能卡顿，这是正常现象。");
			try
			{
				ProcessStartInfo processStartInfo = new ProcessStartInfo("cmd.exe", "/c start \"Strata 模型加载中...\" \"" + modelDef3.Bat + "\"");
				processStartInfo.WorkingDirectory = "C:\\Strata";
				processStartInfo.UseShellExecute = true;
				processStartInfo.WindowStyle = ProcessWindowStyle.Normal;
				Process.Start(processStartInfo);
			}
			catch (Exception ex)
			{
				Console.WriteLine("[错误] 无法启动: " + ex.Message);
				return Done(1, noPause);
			}
		}
		Stopwatch stopwatch = Stopwatch.StartNew();
		int num2 = 0;
		while (stopwatch.Elapsed.TotalSeconds < 1800.0)
		{
			Thread.Sleep(1500);
			if (Health(modelDef3) != null)
			{
				Console.WriteLine();
				PrintReady(modelDef3, (int)stopwatch.Elapsed.TotalSeconds);
				return Done(0, noPause);
			}
			int num3 = (int)stopwatch.Elapsed.TotalSeconds;
			if (num3 - num2 >= 15)
			{
				num2 = num3;
				Console.WriteLine("  ... 已等待 " + num3 + " 秒");
			}
		}
		Console.WriteLine();
		Console.WriteLine("[失败] 8 分钟内模型未就绪，请查看加载窗口或日志：");
		Console.WriteLine("  " + modelDef3.LogFile);
		return Done(1, noPause);
	}

	private static ModelDef Resolve(string want, ModelDef running, bool yes, bool noPause)
	{
		ModelDef[] array = Options();
		if (want != null)
		{
			ModelDef modelDef = Find(want);
			if (modelDef != null)
			{
				return modelDef;
			}
			Console.WriteLine("[错误] 未知模型 '" + want + "'，可用: " + Keys());
			return null;
		}
		if (running != null)
		{
			Console.WriteLine("当前运行: " + running.Title);
			if (noPause)
			{
				return running;
			}
			Console.WriteLine("要切换到哪个模型？（会先卸载当前模型，不能同时运行；选当前运行的则直接退出）");
			for (int i = 0; i < array.Length; i++)
			{
				Console.WriteLine("  " + (i + 1) + ") " + array[i].Title + ((array[i].Key == running.Key) ? "   [运行中]" : ""));
			}
			Console.Write("输入 1-" + array.Length + " 回车切换/确认，直接回车退出: ");
			string text = "";
			try
			{
				text = Console.ReadLine();
			}
			catch
			{
			}
			text = (text ?? "").Trim();
			if (int.TryParse(text, out var result) && result >= 1 && result <= array.Length)
			{
				return array[result - 1];
			}
			ModelDef modelDef2 = Find(text);
			if (modelDef2 != null)
			{
				return modelDef2;
			}
			return null;
		}
		if (noPause)
		{
			return Flash;
		}
		Console.WriteLine("请选择要启动的模型：");
		for (int i = 0; i < array.Length; i++)
		{
			Console.WriteLine("  " + (i + 1) + ") " + array[i].Title);
		}
		Console.Write("输入 1-" + array.Length + "（回车默认 1）: ");
		string text2 = "";
		try
		{
			text2 = Console.ReadLine();
		}
		catch
		{
		}
		text2 = (text2 ?? "").Trim();
		if (int.TryParse(text2, out var result2) && result2 >= 1 && result2 <= array.Length)
		{
			return array[result2 - 1];
		}
		ModelDef modelDef3 = Find(text2);
		if (modelDef3 != null)
		{
			return modelDef3;
		}
		return Flash;
	}

	private static ModelDef Find(string key)
	{
		if (key == null)
		{
			return null;
		}
		ModelDef[] array = Options();
		foreach (ModelDef modelDef in array)
		{
			if (modelDef.Key == key)
			{
				return modelDef;
			}
		}
		return null;
	}

	private static string Keys()
	{
		List<string> list = new List<string>();
		ModelDef[] array = Options();
		foreach (ModelDef modelDef in array)
		{
			list.Add(modelDef.Key);
		}
		return string.Join(" / ", list.ToArray());
	}

	private static void PrintReady(ModelDef m, int seconds)
	{
		Console.WriteLine("[就绪] " + m.Title + ((seconds > 0) ? ("，用时约 " + seconds + " 秒") : ""));
		Console.WriteLine("  API: " + m.BaseUrl() + "    Key: strata-local-2026    上下文: " + m.Context + " tokens");
		Console.WriteLine("  DSH 模型选择器: " + m.DshRoute);
		Console.WriteLine("  " + m.Note);
		Console.WriteLine();
		Console.WriteLine("  浏览器聊天页面: http://127.0.0.1:" + m.Port + "/");
	}

	private static void Line()
	{
		Console.WriteLine("==============================================================");
	}

	private static string Health(ModelDef m)
	{
		try
		{
			HttpWebRequest httpWebRequest = (HttpWebRequest)WebRequest.Create(m.HealthUrl());
			httpWebRequest.Timeout = 4000;
			httpWebRequest.ReadWriteTimeout = 4000;
			httpWebRequest.Headers["Authorization"] = "Bearer strata-local-2026";
			using HttpWebResponse httpWebResponse = (HttpWebResponse)httpWebRequest.GetResponse();
			using StreamReader streamReader = new StreamReader(httpWebResponse.GetResponseStream(), Encoding.UTF8);
			return streamReader.ReadToEnd();
		}
		catch (WebException ex)
		{
			if (ex.Response is HttpWebResponse { StatusCode: HttpStatusCode.Unauthorized })
			{
				return "HTTP 401";
			}
			return null;
		}
		catch
		{
			return null;
		}
	}

	private static int WindowCount(string bat)
	{
		int num = 0;
		try
		{
			ManagementObjectSearcher managementObjectSearcher = new ManagementObjectSearcher("SELECT ProcessId, CommandLine FROM Win32_Process WHERE Name='cmd.exe'");
			foreach (ManagementObject item in managementObjectSearcher.Get())
			{
				string text = Convert.ToString(item["CommandLine"]);
				if (text != null && text.IndexOf(Path.GetFileName(bat), StringComparison.OrdinalIgnoreCase) >= 0)
				{
					num++;
				}
			}
		}
		catch
		{
		}
		return num;
	}

	private static int StopAllModels()
	{
		int num = 0;
		UnloadEngines();
		try
		{
			ManagementObjectSearcher managementObjectSearcher = new ManagementObjectSearcher("SELECT ProcessId, CommandLine FROM Win32_Process WHERE Name='cmd.exe'");
			List<int> list = new List<int>();
			foreach (ManagementObject item in managementObjectSearcher.Get())
			{
				string text = Convert.ToString(item["CommandLine"]);
				if (text == null)
				{
					continue;
				}
				bool flag = false;
				ModelDef[] all = All;
				foreach (ModelDef modelDef in all)
				{
					if (text.IndexOf(Path.GetFileName(modelDef.Bat), StringComparison.OrdinalIgnoreCase) >= 0)
					{
						flag = true;
						break;
					}
				}
				if (flag)
				{
					list.Add(Convert.ToInt32(item["ProcessId"]));
				}
			}
			foreach (int item2 in list)
			{
				Run("taskkill", "/F /T /PID " + item2);
				num++;
			}
		}
		catch
		{
		}
		try
		{
			ManagementObjectSearcher managementObjectSearcher = new ManagementObjectSearcher("SELECT ProcessId, CommandLine FROM Win32_Process WHERE Name='python.exe'");
			foreach (ManagementObject item3 in managementObjectSearcher.Get())
			{
				string text = Convert.ToString(item3["CommandLine"]);
				if (text != null && text.IndexOf("C:\\Strata\\serve\\server.py", StringComparison.OrdinalIgnoreCase) >= 0)
				{
					int current = Convert.ToInt32(item3["ProcessId"]);
					try
					{
						Process.GetProcessById(current).Kill();
					}
					catch
					{
					}
					num++;
				}
			}
		}
		catch
		{
		}
		string[] array = new string[2] { "strata", "strata-dsv41" };
		foreach (string processName in array)
		{
			Process[] processesByName = Process.GetProcessesByName(processName);
			foreach (Process process in processesByName)
			{
				string text2 = "";
				try
				{
					text2 = process.MainModule.FileName;
				}
				catch
				{
				}
				if (text2.Length == 0 || text2.IndexOf("C:\\Strata", StringComparison.OrdinalIgnoreCase) >= 0)
				{
					try
					{
						process.Kill();
						num++;
					}
					catch
					{
					}
				}
			}
		}
		if (num > 0)
		{
			Console.WriteLine("已卸载当前模型（关闭模型窗口与进程），等待显存/内存释放 ...");
			Stopwatch stopwatch = Stopwatch.StartNew();
			while (stopwatch.Elapsed.TotalSeconds < 25.0)
			{
				bool flag2 = false;
				ModelDef[] all = All;
				foreach (ModelDef modelDef in all)
				{
					if (Health(modelDef) != null)
					{
						flag2 = true;
						break;
					}
				}
				if (!flag2)
				{
					break;
				}
				Thread.Sleep(1000);
			}
		}
		return num;
	}

	private static void UnloadEngines()
	{
		bool flag = false;
		ModelDef[] all = All;
		foreach (ModelDef modelDef in all)
		{
			try
			{
				HttpWebRequest httpWebRequest = (HttpWebRequest)WebRequest.Create("http://127.0.0.1:" + modelDef.Port + "/unload?wait=1");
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
				Console.WriteLine("  已请求 127.0.0.1:" + modelDef.Port + " 的引擎自行卸载（/unload?wait=1）");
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
			process.WaitForExit(15000);
			return result;
		}
		catch
		{
			return "";
		}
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
