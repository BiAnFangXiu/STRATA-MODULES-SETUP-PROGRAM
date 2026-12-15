using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Management;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.CodeAnalysis;

[assembly: Debuggable(DebuggableAttribute.DebuggingModes.IgnoreSymbolStoreSequencePoints)]
[assembly: CompilationRelaxations(8)]
[assembly: RuntimeCompatibility(WrapNonExceptionThrows = true)]
[assembly: TargetFramework(".NETFramework,Version=v4.8", FrameworkDisplayName = ".NET Framework 4.8")]
[assembly: AssemblyVersion("1.0.4.0")]
[assembly: AssemblyFileVersion("1.0.4.0")]
[assembly: AssemblyInformationalVersion("v1.0.4")]
namespace Microsoft.CodeAnalysis
{
	[CompilerGenerated]
	[Embedded]
	internal sealed class EmbeddedAttribute : Attribute
	{
	}
}
namespace System.Runtime.CompilerServices
{
	[CompilerGenerated]
	[Embedded]
	[AttributeUsage(AttributeTargets.Module, AllowMultiple = false, Inherited = false)]
	internal sealed class RefSafetyRulesAttribute : Attribute
	{
		public readonly int Version;

		public RefSafetyRulesAttribute(int P_0)
		{
			Version = P_0;
		}
	}
}
internal sealed class StrataConfig
{
	public string Path = "";

	public string Log = "";

	public string ModelName = "";

	public string DisplayName = "";

	public string Arch = "";

	public string Exe = "";

	public string Native = "";

	public int Port;

	public double Context;

	public string Key = "";

	public bool NativeExists()
	{
		try
		{
			return Native.Length == 0 || File.Exists(Native);
		}
		catch
		{
			return false;
		}
	}
}
internal static class EnvScan
{
	private static readonly object _lock = new object();

	private static bool _done;

	private static string _installDir = "";

	private static string _python = "python";

	private static List<StrataConfig> _configs = new List<StrataConfig>();

	private static string _modelRoot = "";

	private static string _gpuName = "";

	private static string _gpuDetail = "";

	private static int _gpuCount;

	private static List<string> _gpuNames = new List<string>();

	private static readonly Regex ReConfigArg = new Regex("(?:\"--config\"|--config)\\s+(?:\"([^\"]+)\"|(\\S+))", RegexOptions.IgnoreCase);

	private static readonly Regex RePort = new Regex("\"port\"\\s*:\\s*(\\d+)");

	private static readonly Regex ReLog = new Regex("\"log\"\\s*:\\s*\"((?:\\\\.|[^\"\\\\])*)\"");

	private static readonly Regex ReModelName = new Regex("\"model_name\"\\s*:\\s*\"([^\"]*)\"");

	private static readonly Regex ReDisplayName = new Regex("\"display_name\"\\s*:\\s*\"((?:\\\\.|[^\"\\\\])*)\"");

	private static readonly Regex ReArch = new Regex("\"arch\"\\s*:\\s*\"([^\"]*)\"");

	private static readonly Regex ReExe = new Regex("\"exe\"\\s*:\\s*\"((?:\\\\.|[^\"\\\\])*)\"");

	private static readonly Regex ReMaxCtx = new Regex("\"--max-context\"\\s*,\\s*\"?(\\d+)\"?");

	private static readonly Regex ReNative = new Regex("\"--native\"\\s*,\\s*\"((?:\\\\.|[^\"\\\\])*)\"");

	public static string InstallDir
	{
		get
		{
			Ensure();
			return _installDir;
		}
	}

	public static string PythonPath
	{
		get
		{
			Ensure();
			return _python;
		}
	}

	public static List<StrataConfig> Configs
	{
		get
		{
			Ensure();
			return _configs;
		}
	}

	public static string ModelRoot
	{
		get
		{
			Ensure();
			return _modelRoot;
		}
	}

	public static string GpuName
	{
		get
		{
			Ensure();
			return _gpuName;
		}
	}

	public static string GpuDetail
	{
		get
		{
			Ensure();
			return _gpuDetail;
		}
	}

	public static int GpuCount
	{
		get
		{
			Ensure();
			return _gpuCount;
		}
	}

	public static List<string> GpuNames
	{
		get
		{
			Ensure();
			return _gpuNames;
		}
	}

	public static bool InstallOk
	{
		get
		{
			Ensure();
			try
			{
				return File.Exists(Path.Combine(_installDir, "serve\\server.py"));
			}
			catch
			{
				return false;
			}
		}
	}

	public static List<int> Ports()
	{
		Ensure();
		List<int> list = new List<int>();
		foreach (StrataConfig config in _configs)
		{
			if (config.Port > 0 && !list.Contains(config.Port))
			{
				list.Add(config.Port);
			}
		}
		list.Sort();
		return list;
	}

	public static void Rescan()
	{
		lock (_lock)
		{
			_done = false;
			_configs = new List<StrataConfig>();
		}
		Ensure();
	}

	private static void Ensure()
	{
		lock (_lock)
		{
			if (!_done)
			{
				_done = true;
				_installDir = DetectInstallDir();
				_python = DetectPython(_installDir);
				_configs = ScanConfigs(_installDir);
				_modelRoot = DetectModelRoot(_configs);
				DetectGpu();
			}
		}
	}

	private static string DetectInstallDir()
	{
		List<string> list = new List<string>();
		string environmentVariable = Environment.GetEnvironmentVariable("STRATA_HOME");
		if (!string.IsNullOrEmpty(environmentVariable))
		{
			list.Add(environmentVariable);
		}
		string text = InstallDirFromProcess();
		if (!string.IsNullOrEmpty(text))
		{
			list.Insert(0, text);
		}
		try
		{
			list.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Strata"));
		}
		catch
		{
		}
		try
		{
			list.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "Strata"));
		}
		catch
		{
		}
		try
		{
			list.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Strata"));
		}
		catch
		{
		}
		list.Add("C:\\Strata");
		foreach (string item in list)
		{
			if (LooksLikeInstall(item))
			{
				return item;
			}
		}
		try
		{
			DriveInfo[] drives = DriveInfo.GetDrives();
			foreach (DriveInfo driveInfo in drives)
			{
				try
				{
					if (driveInfo.IsReady)
					{
						string text2 = Path.Combine(driveInfo.RootDirectory.FullName, "Strata");
						if (LooksLikeInstall(text2))
						{
							return text2;
						}
					}
				}
				catch
				{
				}
			}
		}
		catch
		{
		}
		if (!string.IsNullOrEmpty(environmentVariable))
		{
			return environmentVariable;
		}
		return "C:\\Strata";
	}

	private static bool LooksLikeInstall(string dir)
	{
		if (string.IsNullOrEmpty(dir))
		{
			return false;
		}
		try
		{
			return File.Exists(Path.Combine(dir, "serve\\server.py")) || Directory.Exists(Path.Combine(dir, "serve"));
		}
		catch
		{
			return false;
		}
	}

	private static string InstallDirFromProcess()
	{
		try
		{
			using ManagementObjectSearcher managementObjectSearcher = new ManagementObjectSearcher("SELECT ProcessId, CommandLine FROM Win32_Process WHERE Name='python.exe'");
			using ManagementObjectCollection managementObjectCollection = managementObjectSearcher.Get();
			foreach (ManagementObject item in managementObjectCollection)
			{
				string text = Convert.ToString(item["CommandLine"]);
				if (string.IsNullOrEmpty(text) || text.IndexOf("server.py", StringComparison.OrdinalIgnoreCase) < 0)
				{
					continue;
				}
				Match match = ReConfigArg.Match(text);
				if (!match.Success)
				{
					continue;
				}
				string path = (match.Groups[1].Success ? match.Groups[1].Value : match.Groups[2].Value);
				try
				{
					string directoryName = Path.GetDirectoryName(Path.GetFullPath(path));
					if (LooksLikeInstall(directoryName))
					{
						return directoryName;
					}
				}
				catch
				{
				}
			}
		}
		catch
		{
		}
		try
		{
			Process[] processesByName = Process.GetProcessesByName("strata");
			foreach (Process process in processesByName)
			{
				try
				{
					string directoryName2 = Path.GetDirectoryName(process.MainModule.FileName);
					if (directoryName2 != null && directoryName2.IndexOf("engine", StringComparison.OrdinalIgnoreCase) >= 0)
					{
						string directoryName3 = Path.GetDirectoryName(directoryName2);
						if (LooksLikeInstall(directoryName3))
						{
							return directoryName3;
						}
					}
				}
				catch
				{
				}
			}
		}
		catch
		{
		}
		return null;
	}

	private static string DetectPython(string dir)
	{
		try
		{
			string text = Path.Combine(dir, ".venv\\Scripts\\python.exe");
			if (File.Exists(text))
			{
				return text;
			}
			string[] directories = Directory.GetDirectories(dir, ".venv*");
			for (int i = 0; i < directories.Length; i++)
			{
				string text2 = Path.Combine(directories[i], "Scripts\\python.exe");
				if (File.Exists(text2))
				{
					return text2;
				}
			}
		}
		catch
		{
		}
		return "python";
	}

	private static List<StrataConfig> ScanConfigs(string dir)
	{
		List<StrataConfig> list = new List<StrataConfig>();
		string[] array = new string[0];
		try
		{
			array = Directory.GetFiles(dir, "strata-*.json");
		}
		catch
		{
		}
		Array.Sort(array, StringComparer.OrdinalIgnoreCase);
		string[] array2 = array;
		foreach (string path in array2)
		{
			try
			{
				string input = File.ReadAllText(path, Encoding.UTF8);
				StrataConfig strataConfig = new StrataConfig();
				strataConfig.Path = path;
				strataConfig.Key = Slug(Path.GetFileNameWithoutExtension(path).Replace("strata-", ""));
				Match match = RePort.Match(input);
				if (match.Success)
				{
					int.TryParse(match.Groups[1].Value, out strataConfig.Port);
				}
				strataConfig.Log = Unescape(ReLog.Match(input));
				strataConfig.ModelName = ReModelName.Match(input).Groups[1].Value;
				strataConfig.DisplayName = Unescape(ReDisplayName.Match(input));
				strataConfig.Arch = ReArch.Match(input).Groups[1].Value;
				strataConfig.Exe = Unescape(ReExe.Match(input));
				strataConfig.Native = Unescape(ReNative.Match(input));
				Match match2 = ReMaxCtx.Match(input);
				if (match2.Success)
				{
					double.TryParse(match2.Groups[1].Value, out strataConfig.Context);
				}
				list.Add(strataConfig);
			}
			catch
			{
			}
		}
		return list;
	}

	private static string Unescape(Match m)
	{
		if (!m.Success || m.Groups.Count < 2)
		{
			return "";
		}
		string text = m.Groups[1].Value;
		try
		{
			text = Regex.Unescape(text);
		}
		catch
		{
		}
		return text;
	}

	private static string DetectModelRoot(List<StrataConfig> configs)
	{
		string text = null;
		int num = -1;
		foreach (StrataConfig config in configs)
		{
			string text2 = ModelRootOf(config.Native);
			if (!string.IsNullOrEmpty(text2) && Directory.Exists(text2))
			{
				int num2 = CountModels(text2);
				if (num2 > num)
				{
					num = num2;
					text = text2;
				}
			}
		}
		if (!string.IsNullOrEmpty(text))
		{
			return text;
		}
		string[] array = new string[3] { "I:\\Strata-data", "D:\\Strata-data", "C:\\Strata" };
		foreach (string text3 in array)
		{
			if (Directory.Exists(text3))
			{
				return text3;
			}
		}
		return "C:\\Strata";
	}

	private static string ModelRootOf(string native)
	{
		if (string.IsNullOrEmpty(native))
		{
			return null;
		}
		try
		{
			string directoryName = Path.GetDirectoryName(native);
			string text = directoryName;
			for (int i = 0; i < 4; i++)
			{
				if (string.IsNullOrEmpty(text))
				{
					break;
				}
				if (string.Equals(Path.GetFileName(text), "models", StringComparison.OrdinalIgnoreCase))
				{
					return Path.GetDirectoryName(text);
				}
				text = Path.GetDirectoryName(text);
			}
			return directoryName;
		}
		catch
		{
			return null;
		}
	}

	private static int CountModels(string dir)
	{
		try
		{
			return Directory.GetFiles(dir, "*.gguf", SearchOption.AllDirectories).Length;
		}
		catch
		{
			return 0;
		}
	}

	private static void DetectGpu()
	{
		_gpuName = "";
		_gpuCount = 0;
		_gpuDetail = "";
		_gpuNames = new List<string>();
		try
		{
			using Process process = Process.Start(new ProcessStartInfo("nvidia-smi", "--query-gpu=name,memory.total --format=csv,noheader,nounits")
			{
				UseShellExecute = false,
				CreateNoWindow = true,
				RedirectStandardOutput = true,
				RedirectStandardError = true
			});
			string text = process.StandardOutput.ReadToEnd();
			process.StandardError.ReadToEnd();
			if (!process.WaitForExit(2500))
			{
				try
				{
					process.Kill();
				}
				catch
				{
				}
			}
			string[] array = (text ?? "").Split(new char[2] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
			List<string> list = new List<string>();
			string[] array2 = array;
			for (int i = 0; i < array2.Length; i++)
			{
				string text2 = array2[i].Trim();
				if (text2.Length != 0)
				{
					list.Add(text2);
					string text3 = text2.Split(',')[0].Trim();
					_gpuNames.Add(text3);
					if (_gpuName.Length == 0)
					{
						_gpuName = text3;
					}
				}
			}
			_gpuCount = list.Count;
			_gpuDetail = string.Join("   ", list.ToArray());
		}
		catch
		{
		}
		if (_gpuName.Length == 0)
		{
			_gpuName = "未检测到 NVIDIA GPU";
		}
	}

	private static string Slug(string s)
	{
		return Regex.Replace((s ?? "").Trim().ToLowerInvariant(), "[^a-z0-9_.-]+", "-").Trim('-');
	}
}
internal sealed class LiveLog
{
	private readonly object _lock = new object();

	private System.Threading.Timer _timer;

	private string _path;

	private Action<string> _sink;

	private Action _onRestart;

	private long _pos;

	private string _rest = "";

	private Decoder _decoder = Encoding.UTF8.GetDecoder();

	public string Path
	{
		get
		{
			lock (_lock)
			{
				return _path;
			}
		}
	}

	public bool Active
	{
		get
		{
			lock (_lock)
			{
				return _path != null;
			}
		}
	}

	public void Start(string path, Action<string> sink, Action onRestart)
	{
		lock (_lock)
		{
			StopLocked();
			if (!string.IsNullOrEmpty(path) && sink != null)
			{
				_path = path;
				_sink = sink;
				_onRestart = onRestart;
				_rest = "";
				_decoder = Encoding.UTF8.GetDecoder();
				try
				{
					_pos = (File.Exists(path) ? new FileInfo(path).Length : 0);
				}
				catch
				{
					_pos = 0L;
				}
				_timer = new System.Threading.Timer(delegate
				{
					Tick();
				}, null, 250, 700);
			}
		}
	}

	public void Stop()
	{
		lock (_lock)
		{
			StopLocked();
		}
	}

	private void StopLocked()
	{
		if (_timer != null)
		{
			try
			{
				_timer.Dispose();
			}
			catch
			{
			}
			_timer = null;
		}
		_path = null;
		_sink = null;
		_onRestart = null;
		_rest = "";
	}

	private void Tick()
	{
		string path;
		Action<string> sink;
		Action onRestart;
		lock (_lock)
		{
			path = _path;
			sink = _sink;
			onRestart = _onRestart;
		}
		if (path == null || sink == null)
		{
			return;
		}
		try
		{
			if (!File.Exists(path))
			{
				return;
			}
			using FileStream fileStream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
			long length = fileStream.Length;
			long num;
			lock (_lock)
			{
				num = _pos;
			}
			if (length < num)
			{
				lock (_lock)
				{
					_pos = 0L;
					_rest = "";
					_decoder = Encoding.UTF8.GetDecoder();
				}
				num = 0L;
				if (onRestart != null)
				{
					try
					{
						onRestart();
					}
					catch
					{
					}
				}
			}
			if (length == num)
			{
				return;
			}
			fileStream.Seek(num, SeekOrigin.Begin);
			byte[] array = new byte[262144];
			int num2 = fileStream.Read(array, 0, array.Length);
			if (num2 <= 0)
			{
				return;
			}
			string text;
			lock (_lock)
			{
				char[] array2 = new char[_decoder.GetCharCount(array, 0, num2)];
				int chars = _decoder.GetChars(array, 0, num2, array2, 0);
				text = _rest + new string(array2, 0, chars);
				_pos = num + num2;
			}
			int num3 = text.LastIndexOf('\n');
			if (num3 < 0)
			{
				lock (_lock)
				{
					_rest = text;
					return;
				}
			}
			string[] array3 = text.Substring(0, num3).Split('\n');
			lock (_lock)
			{
				_rest = text.Substring(num3 + 1);
			}
			string[] array4 = array3;
			for (int i = 0; i < array4.Length; i++)
			{
				string text2 = array4[i].TrimEnd('\r');
				if (text2.Length != 0)
				{
					sink(text2);
				}
			}
		}
		catch
		{
		}
	}
}
internal static class EngineLogFinder
{
	private static readonly Regex ConfigArg = new Regex("(?:\"--config\"|--config)\\s+(?:\"([^\"]+)\"|(\\S+))", RegexOptions.IgnoreCase);

	public static string ForPort(int port)
	{
		if (port <= 0)
		{
			return null;
		}
		string text = ConfigFromProcess(port);
		if (!string.IsNullOrEmpty(text))
		{
			string text2 = LogOfConfig(text);
			if (!string.IsNullOrEmpty(text2))
			{
				return text2;
			}
		}
		List<string> list = new List<string>();
		foreach (string item in EnumerateConfigs())
		{
			if (PortOfConfig(item) == port)
			{
				string text3 = LogOfConfig(item);
				if (!string.IsNullOrEmpty(text3) && !list.Contains(text3))
				{
					list.Add(text3);
				}
			}
		}
		string text4 = Newest(list);
		if (!string.IsNullOrEmpty(text4))
		{
			return text4;
		}
		return NewestLog(port);
	}

	public static string ForStarting(out int port)
	{
		port = 0;
		try
		{
			if (Process.GetProcessesByName("python").Length == 0)
			{
				return null;
			}
		}
		catch
		{
		}
		try
		{
			using ManagementObjectSearcher managementObjectSearcher = new ManagementObjectSearcher("SELECT ProcessId, CommandLine FROM Win32_Process WHERE Name='python.exe'");
			using ManagementObjectCollection managementObjectCollection = managementObjectSearcher.Get();
			foreach (ManagementObject item in managementObjectCollection)
			{
				string text = Convert.ToString(item["CommandLine"]);
				if (string.IsNullOrEmpty(text) || text.IndexOf("server.py", StringComparison.OrdinalIgnoreCase) < 0)
				{
					continue;
				}
				Match match = ConfigArg.Match(text);
				if (match.Success)
				{
					string path = (match.Groups[1].Success ? match.Groups[1].Value : match.Groups[2].Value);
					string text2 = LogOfConfig(path);
					if (!string.IsNullOrEmpty(text2))
					{
						port = PortOfConfig(path);
						return text2;
					}
				}
			}
		}
		catch
		{
		}
		return null;
	}

	private static string ConfigFromProcess(int port)
	{
		try
		{
			using ManagementObjectSearcher managementObjectSearcher = new ManagementObjectSearcher("SELECT ProcessId, CommandLine FROM Win32_Process WHERE Name='python.exe'");
			using ManagementObjectCollection managementObjectCollection = managementObjectSearcher.Get();
			foreach (ManagementObject item in managementObjectCollection)
			{
				string text = Convert.ToString(item["CommandLine"]);
				if (!string.IsNullOrEmpty(text) && text.IndexOf("server.py", StringComparison.OrdinalIgnoreCase) >= 0 && PortInCommandLine(text, port))
				{
					Match match = ConfigArg.Match(text);
					if (match.Success)
					{
						return match.Groups[1].Success ? match.Groups[1].Value : match.Groups[2].Value;
					}
				}
			}
		}
		catch
		{
		}
		return null;
	}

	private static bool PortInCommandLine(string cmd, int port)
	{
		Match match = Regex.Match(cmd, "(?:\"--port\"|--port)\\s+\"?(\\d+)\"?");
		if (match.Success)
		{
			return match.Groups[1].Value == port.ToString();
		}
		return cmd.IndexOf(":" + port, StringComparison.Ordinal) >= 0;
	}

	private static IEnumerable<string> EnumerateConfigs()
	{
		string[] result = new string[0];
		try
		{
			result = Directory.GetFiles(Strata.StrataDir, "strata-*.json");
		}
		catch
		{
		}
		return result;
	}

	private static string SafeRead(string path)
	{
		try
		{
			return File.ReadAllText(path, Encoding.UTF8);
		}
		catch
		{
			return null;
		}
	}

	private static int PortOfConfig(string path)
	{
		string text = SafeRead(path);
		if (text == null)
		{
			return -1;
		}
		Match match = Regex.Match(text, "\"port\"\\s*:\\s*(\\d+)");
		if (!match.Success)
		{
			return -1;
		}
		if (!int.TryParse(match.Groups[1].Value, out var result))
		{
			return -1;
		}
		return result;
	}

	private static string LogOfConfig(string path)
	{
		string text = SafeRead(path);
		if (text == null)
		{
			return null;
		}
		Match match = Regex.Match(text, "\"log\"\\s*:\\s*\"((?:\\\\.|[^\"\\\\])*)\"");
		if (!match.Success)
		{
			return null;
		}
		string text2 = match.Groups[1].Value;
		try
		{
			text2 = Regex.Unescape(text2);
		}
		catch
		{
		}
		return text2;
	}

	private static string Newest(List<string> paths)
	{
		string result = null;
		DateTime dateTime = DateTime.MinValue;
		foreach (string path in paths)
		{
			try
			{
				if (File.Exists(path))
				{
					DateTime lastWriteTime = File.GetLastWriteTime(path);
					if (lastWriteTime > dateTime)
					{
						dateTime = lastWriteTime;
						result = path;
					}
				}
			}
			catch
			{
			}
		}
		return result;
	}

	private static string NewestLog(int port)
	{
		string result = null;
		DateTime dateTime = DateTime.MinValue;
		try
		{
			string[] files = Directory.GetFiles(Strata.StrataDir, "strata-*.log");
			string[] array = files;
			foreach (string text in array)
			{
				if (text.IndexOf("-" + port + ".", StringComparison.Ordinal) >= 0)
				{
					result = text;
					break;
				}
			}
			DateTime dateTime2 = DateTime.Now.AddMinutes(-30.0);
			array = files;
			foreach (string text2 in array)
			{
				DateTime lastWriteTime = File.GetLastWriteTime(text2);
				if (lastWriteTime > dateTime2 && lastWriteTime > dateTime)
				{
					dateTime = lastWriteTime;
					result = text2;
				}
			}
		}
		catch
		{
		}
		return result;
	}
}
internal static class Program
{
	[STAThread]
	private static void Main()
	{
		Application.EnableVisualStyles();
		Application.SetCompatibleTextRenderingDefault(defaultValue: false);
		try
		{
			Application.Run(new MainForm());
		}
		catch (Exception ex)
		{
			try
			{
				File.WriteAllText(Path.Combine(Path.GetTempPath(), "strata_gui_error.txt"), ex.ToString());
			}
			catch
			{
			}
			MessageBox.Show(ex.Message, "Strata 本地模型 - 启动失败", MessageBoxButtons.OK, MessageBoxIcon.Hand);
		}
	}
}
internal static class Theme
{
	public static readonly Color Bg;

	public static readonly Color Card;

	public static readonly Color CardAlt;

	public static readonly Color Border;

	public static readonly Color Text;

	public static readonly Color Muted;

	public static readonly Color Accent;

	public static readonly Color AccentHover;

	public static readonly Color AccentDown;

	public static readonly Color Ok;

	public static readonly Color Warn;

	public static readonly Color Err;

	public static readonly Color ConsoleBg;

	public static readonly Color ConsoleText;

	public static readonly Color ConsoleDim;

	public static readonly Color Engine;

	public static Font Ui;

	public static Font UiBold;

	public static Font UiSmall;

	public static Font Title;

	public static Font Mono;

	public static Font SectionFont;

	public static float Scale;

	public static int Px(int v)
	{
		return (int)Math.Round((float)v * Scale);
	}

	static Theme()
	{
		Bg = Color.FromArgb(24, 27, 33);
		Card = Color.FromArgb(34, 38, 46);
		CardAlt = Color.FromArgb(29, 33, 40);
		Border = Color.FromArgb(49, 55, 66);
		Text = Color.FromArgb(230, 233, 238);
		Muted = Color.FromArgb(147, 156, 169);
		Accent = Color.FromArgb(192, 138, 90);
		AccentHover = Color.FromArgb(210, 155, 105);
		AccentDown = Color.FromArgb(169, 117, 75);
		Ok = Color.FromArgb(95, 208, 138);
		Warn = Color.FromArgb(224, 179, 77);
		Err = Color.FromArgb(229, 113, 107);
		ConsoleBg = Color.FromArgb(13, 15, 19);
		ConsoleText = Color.FromArgb(214, 220, 230);
		ConsoleDim = Color.FromArgb(109, 118, 132);
		Engine = Color.FromArgb(127, 168, 196);
		Scale = 1f;
		try
		{
			Ui = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Regular, GraphicsUnit.Point);
			UiBold = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Bold, GraphicsUnit.Point);
			UiSmall = new Font("Microsoft YaHei UI", 8.25f, FontStyle.Regular, GraphicsUnit.Point);
			Title = new Font("Microsoft YaHei UI", 15f, FontStyle.Bold, GraphicsUnit.Point);
			SectionFont = new Font("Microsoft YaHei UI", 9f, FontStyle.Bold, GraphicsUnit.Point);
		}
		catch
		{
			Ui = SystemFonts.MessageBoxFont;
			UiBold = new Font(Ui, FontStyle.Bold);
			UiSmall = new Font(Ui.FontFamily, 8f);
			Title = new Font(Ui.FontFamily, 15f, FontStyle.Bold);
			SectionFont = new Font(Ui, FontStyle.Bold);
		}
		Mono = new Font("Consolas", 9.5f, FontStyle.Regular, GraphicsUnit.Point);
	}

	public static GraphicsPath RoundRect(Rectangle r, int radius)
	{
		GraphicsPath graphicsPath = new GraphicsPath();
		if (radius <= 0)
		{
			graphicsPath.AddRectangle(r);
			return graphicsPath;
		}
		int num = radius * 2;
		if (num > r.Width)
		{
			num = r.Width;
		}
		if (num > r.Height)
		{
			num = r.Height;
		}
		graphicsPath.AddArc(r.X, r.Y, num, num, 180f, 90f);
		graphicsPath.AddArc(r.Right - num, r.Y, num, num, 270f, 90f);
		graphicsPath.AddArc(r.Right - num, r.Bottom - num, num, num, 0f, 90f);
		graphicsPath.AddArc(r.X, r.Bottom - num, num, num, 90f, 90f);
		graphicsPath.CloseFigure();
		return graphicsPath;
	}

	public static void FillRound(Graphics g, Rectangle r, int radius, Color color)
	{
		g.SmoothingMode = SmoothingMode.AntiAlias;
		using GraphicsPath path = RoundRect(r, radius);
		using SolidBrush brush = new SolidBrush(color);
		g.FillPath(brush, path);
	}

	public static void StrokeRound(Graphics g, Rectangle r, int radius, Color color)
	{
		g.SmoothingMode = SmoothingMode.AntiAlias;
		using GraphicsPath path = RoundRect(r, radius);
		using Pen pen = new Pen(color);
		g.DrawPath(pen, path);
	}
}
internal enum ButtonKind
{
	Primary,
	Danger,
	Ghost
}
internal sealed class FlatButton : Control
{
	private bool _hover;

	private bool _down;

	public ButtonKind Kind { get; set; }

	public int Corner { get; set; }

	public FlatButton()
	{
		SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, value: true);
		Kind = ButtonKind.Primary;
		Corner = 9;
		Font = Theme.UiBold;
		Cursor = Cursors.Hand;
		Size = new Size(120, 38);
		BackColor = Theme.Card;
	}

	protected override void OnMouseEnter(EventArgs e)
	{
		_hover = true;
		Invalidate();
		base.OnMouseEnter(e);
	}

	protected override void OnMouseLeave(EventArgs e)
	{
		_hover = false;
		_down = false;
		Invalidate();
		base.OnMouseLeave(e);
	}

	protected override void OnMouseDown(MouseEventArgs e)
	{
		_down = true;
		Invalidate();
		base.OnMouseDown(e);
	}

	protected override void OnMouseUp(MouseEventArgs e)
	{
		_down = false;
		Invalidate();
		base.OnMouseUp(e);
	}

	protected override void OnEnabledChanged(EventArgs e)
	{
		Invalidate();
		base.OnEnabledChanged(e);
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics graphics = e.Graphics;
		Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
		Color color;
		Color color2;
		Color foreColor;
		if (Kind == ButtonKind.Primary)
		{
			if (Enabled)
			{
				if (_down)
				{
					color = Theme.AccentDown;
				}
				else
				{
					color = (_hover ? Theme.AccentHover : Theme.Accent);
				}
			}
			else
			{
				color = Color.FromArgb(58, 53, 48);
			}
			color2 = color;
			foreColor = ((!Enabled) ? Color.FromArgb(128, 119, 108) : Color.FromArgb(26, 20, 14));
		}
		else if (Kind == ButtonKind.Danger)
		{
			Color color3;
			if (Enabled)
			{
				if (_down)
				{
					color3 = Color.FromArgb(142, 63, 60);
				}
				else
				{
					color3 = (_hover ? Color.FromArgb(110, 51, 49) : Color.FromArgb(53, 38, 39));
				}
			}
			else
			{
				color3 = Color.FromArgb(64, 46, 46);
			}
			color = color3;
			color2 = ((!Enabled) ? Color.FromArgb(69, 58, 58) : Color.FromArgb(181, 85, 81));
			foreColor = ((!Enabled) ? Color.FromArgb(120, 108, 108) : Color.FromArgb(242, 180, 177));
		}
		else
		{
			color = (_hover ? Color.FromArgb(44, 50, 60) : Color.FromArgb(36, 41, 49));
			color2 = Theme.Border;
			foreColor = ((!Enabled) ? Theme.Muted : Theme.Text);
		}
		Theme.FillRound(graphics, r, Corner, color);
		if (Kind != ButtonKind.Primary)
		{
			Theme.StrokeRound(graphics, r, Corner, color2);
		}
		TextRenderer.DrawText(graphics, Text, Font, ClientRectangle, foreColor, TextFormatFlags.EndEllipsis | TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
	}
}
internal sealed class Card : Panel
{
	public string Title { get; set; }

	public string Hint { get; set; }

	public Color TitleColor { get; set; }

	public Card()
	{
		SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, value: true);
		BackColor = Theme.Card;
		TitleColor = Theme.Muted;
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics graphics = e.Graphics;
		Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
		Theme.FillRound(graphics, r, 12, Theme.Card);
		Theme.StrokeRound(graphics, r, 12, Theme.Border);
		if (!string.IsNullOrEmpty(Title))
		{
			using (SolidBrush brush = new SolidBrush(Theme.Accent))
			{
				graphics.FillRectangle(brush, new Rectangle(16, 17, 3, 14));
			}
			TextRenderer.DrawText(graphics, Title, Theme.SectionFont, new Rectangle(28, 14, Width - 120, 20), TitleColor, TextFormatFlags.VerticalCenter);
		}
		if (!string.IsNullOrEmpty(Hint))
		{
			TextRenderer.DrawText(graphics, Hint, Theme.UiSmall, new Rectangle(Width - 150, 15, 134, 18), Theme.Muted, TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
		}
	}
}
internal sealed class StatusPill : Control
{
	private string _text = "未运行";

	private Color _color = Theme.Muted;

	public StatusPill()
	{
		SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, value: true);
		Size = new Size(120, 30);
		BackColor = Theme.Bg;
	}

	public void SetState(string text, Color color)
	{
		_text = text;
		_color = color;
		Invalidate();
	}

	protected override void OnResize(EventArgs e)
	{
		Invalidate();
		base.OnResize(e);
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics graphics = e.Graphics;
		graphics.SmoothingMode = SmoothingMode.AntiAlias;
		Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
		Theme.FillRound(graphics, r, Height / 2, Color.FromArgb(38, _color));
		Theme.StrokeRound(graphics, r, Height / 2, Color.FromArgb(90, _color));
		int num = Height / 2;
		using (SolidBrush brush = new SolidBrush(_color))
		{
			graphics.FillEllipse(brush, new Rectangle(13, num - 4, 8, 8));
		}
		TextRenderer.DrawText(graphics, _text, Theme.UiBold, new Rectangle(26, 0, Width - 32, Height), _color, TextFormatFlags.VerticalCenter);
	}
}
internal sealed class SplitterBar : Control
{
	private bool _hot;

	private bool _drag;

	private int _startX;

	private int _startY;

	public Action<int> Drag;

	public Action Dropped;

	// false: a horizontal bar dragged up/down (cursor SizeNS); true: a vertical bar dragged left/right (cursor SizeWE)
	public bool Vertical;

	public SplitterBar()
	{
		SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, value: true);
		Cursor = Cursors.SizeNS;
		BackColor = Theme.Bg;
		Size = new Size(200, 8);
	}

	public void SetVertical(bool vertical)
	{
		Vertical = vertical;
		Cursor = (vertical ? Cursors.SizeWE : Cursors.SizeNS);
	}

	protected override void OnMouseEnter(EventArgs e)
	{
		_hot = true;
		Invalidate();
		base.OnMouseEnter(e);
	}

	protected override void OnMouseLeave(EventArgs e)
	{
		_hot = false;
		if (!_drag)
		{
			Invalidate();
		}
		base.OnMouseLeave(e);
	}

	protected override void OnMouseDown(MouseEventArgs e)
	{
		if (e.Button == MouseButtons.Left)
		{
			_drag = true;
			_startX = Cursor.Position.X;
			_startY = Cursor.Position.Y;
			Capture = true;
			Invalidate();
		}
		base.OnMouseDown(e);
	}

	protected override void OnMouseMove(MouseEventArgs e)
	{
		if (_drag)
		{
			if (Vertical)
			{
				int num = Cursor.Position.X;
				int num2 = num - _startX;
				if (num2 != 0)
				{
					_startX = num;
					if (Drag != null)
					{
						Drag(num2);
					}
				}
			}
			else
			{
				int num3 = Cursor.Position.Y;
				int num4 = num3 - _startY;
				if (num4 != 0)
				{
					_startY = num3;
					if (Drag != null)
					{
						Drag(num4);
					}
				}
			}
		}
		base.OnMouseMove(e);
	}

	protected override void OnMouseUp(MouseEventArgs e)
	{
		if (_drag)
		{
			_drag = false;
			Capture = false;
			Invalidate();
			if (Dropped != null)
			{
				Dropped();
			}
		}
		base.OnMouseUp(e);
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics graphics = e.Graphics;
		int num = Theme.Px(30);
		int num2 = Math.Max(2, Theme.Px(2));
		Rectangle rect = (Vertical
			? new Rectangle((Width - num2) / 2, (Height - num) / 2, num2, num)
			: new Rectangle((Width - num) / 2, (Height - num2) / 2, num, num2));
		Color color;
		if (_drag)
		{
			color = Theme.Accent;
		}
		else
		{
			color = (_hot ? Color.FromArgb(126, 136, 151) : Color.FromArgb(58, 65, 76));
		}
		using SolidBrush brush = new SolidBrush(color);
		graphics.FillRectangle(brush, rect);
	}
}
internal sealed class ModelInfo
{
	public string Key;

	public string Name;

	public string Spec;

	public string Brief;

	public string Endpoint;

	public int Port;

	public string Tag;

	public string Bat;

	public bool Removable;

	public string ConfigPath;

	public string LogPath;

	public ModelInfo(string key, string name, string spec, string endpoint, int port, string tag, string brief, string bat)
	{
		Key = key;
		Name = name;
		Spec = spec;
		Endpoint = endpoint;
		Port = port;
		Tag = tag;
		Brief = brief;
		Bat = bat;
	}
}
internal sealed class Snapshot
{
	public bool Running;

	public int RunningPort;

	public string RunningName = "";

	public DateTime RunningSince = DateTime.MinValue;

	public bool GpuOk;

	public string GpuName = "";

	public float Util;

	public float MemUsed;

	public float MemTotal;

	public float Temp;

	public float Power;

	public float Fan;

	public float RamUsed;

	public float RamTotal;

	public float CpuPct;

	public string Disk = "";

	public bool[] PortState = new bool[3];

	public DateTime Updated = DateTime.Now;

	public bool PcieOk;

	public float PcieRxKBs;

	public float PcieTxKBs;

	public bool DiskIoOk;

	public float DiskReadKBs;

	public float DiskWriteKBs;

	public double TotalIoGB;

	public double TotalPcieGB;

	public TimeSpan AppUptime;

	public bool ApiLive;

	public string LiveState = "";

	public string LivePhase = "";

	public double LivePrompt;

	public double LivePromptRead;

	public double LivePromptTotal;

	public double LiveGenerated;

	public double LiveMaxTokens;

	public double LiveTokS;

	public double LiveTokSMean;

	public double LivePrefillTokS;

	public double LiveReadTokS;

	public double LiveWindowS;

	public double LiveElapsed;

	public double LiveQueued;

	public double TotalRequests;

	public double TotalPromptTokens;

	public double TotalCompletionTokens;

	public double LastTokens;

	public double LastTokS;

	public double LastPromptTokS;

	public double CtxWindow;

	public double CtxNative;

	public string KvType = "";

	public double KvResident;

	public double MaxOutput;

	public double ThinkBudget;

	public bool ApiOk;

	public string ApiBase = "";

	public string ApiModel = "";

	public string ApiEngine = "";

	public bool ApiLoaded;

	public double ApiUptimeS;

	public bool ApiAuto = true;

	// 多 GPU：每一张卡自己的读数（服务端 /metrics 的 hardware.gpus 或本地 nvidia-smi 的全部行）
	public List<GpuReading> Gpus = new List<GpuReading>();

	// 服务端排队中的请求（net_priority 队列里的等待者）
	public List<QueueItem> Queue = new List<QueueItem>();

	// 服务端当前正在运行（持有模型回合）的请求，含已运行秒数
	public RunningInfo Current;
}
internal sealed class GpuReading
{
	public int Index;

	public string Name = "";

	public float Util;

	public float MemUsed;

	public float MemTotal;

	public float Temp;

	public float Power;

	public float Fan = -1f;
}
internal sealed class QueueItem
{
	public string Ip = "";

	public string Path = "";

	public string Model = "";

	public int Priority;

	public double WaitSeconds;

	public bool Stream;
}
internal sealed class RunningInfo
{
	public string Ip = "";

	public string Path = "";

	public string Model = "";

	public int Priority;

	public double ElapsedSeconds;

	public bool Stream;
}
internal enum StreamKind
{
	Out,
	Err
}
internal static class Strata
{
	public static readonly string Root = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);

	public static readonly string PayloadDir = Path.Combine(Root, "app");

	public static readonly string StartExe = Path.Combine(PayloadDir, "Strata启动模型.exe");

	public static readonly string UnloadExe = Path.Combine(PayloadDir, "Strata卸载模型.exe");

	public static readonly List<ModelInfo> All = new List<ModelInfo>();

	public static string StrataDir => EnvScan.InstallDir;

	public static string Python => EnvScan.PythonPath;

	public static void RefreshModels()
	{
		All.Clear();
		List<StrataConfig> configs = EnvScan.Configs;
		SortedDictionary<int, StrataConfig> sortedDictionary = new SortedDictionary<int, StrataConfig>();
		foreach (StrataConfig item in configs)
		{
			if (item.Port <= 0)
			{
				continue;
			}
			bool num = item.Native.Length > 0 && item.NativeExists();
			bool flag = (DateTime.Now - LogTime(item.Log)).TotalDays <= 7.0;
			if (num || flag)
			{
				if (!sortedDictionary.TryGetValue(item.Port, out var value))
				{
					sortedDictionary[item.Port] = item;
				}
				else if (LogTime(item.Log) > LogTime(value.Log))
				{
					sortedDictionary[item.Port] = item;
				}
			}
		}
		foreach (StrataConfig value2 in sortedDictionary.Values)
		{
			string raw = ((value2.DisplayName.Length > 0) ? value2.DisplayName : ((value2.ModelName.Length > 0) ? value2.ModelName : value2.Key));
			string shownName = ((value2.DisplayName.Length > 0) ? value2.DisplayName : Prettify(raw));
			ModelInfo modelInfo = new ModelInfo(value2.Key, shownName, SpecOf(value2), "http://127.0.0.1:" + value2.Port + "/v1", value2.Port, "自动", BriefOf(value2), FindBat(value2));
			modelInfo.ConfigPath = value2.Path;
			modelInfo.LogPath = value2.Log;
			All.Add(modelInfo);
		}
	}

	private static DateTime LogTime(string path)
	{
		try
		{
			if (!string.IsNullOrEmpty(path) && File.Exists(path))
			{
				return File.GetLastWriteTime(path);
			}
		}
		catch
		{
		}
		return DateTime.MinValue;
	}

	private static string SpecOf(StrataConfig c)
	{
		string text = ((EnvScan.GpuCount > 0) ? (EnvScan.GpuCount + "x" + GpuShort(EnvScan.GpuName)) : "CPU");
		string text2 = "";
		if (c.Context > 0.0)
		{
			text2 = " · " + ShortTok(c.Context) + " 上下文";
		}
		return text + text2;
	}

	private static string BriefOf(StrataConfig c)
	{
		if (!string.IsNullOrEmpty(c.Arch))
		{
			return c.Arch + " · 自动检测";
		}
		return "自动检测";
	}

	private static string GpuShort(string full)
	{
		Match match = Regex.Match(full ?? "", "(V100|A100|H100|L40S?|A10G?|A30|A40|T4|3090|4090|RTX\\s?\\d{4})", RegexOptions.IgnoreCase);
		if (match.Success)
		{
			return match.Groups[1].Value.ToUpperInvariant();
		}
		return "GPU";
	}

	private static string ShortTok(double v)
	{
		if (v >= 1048576.0)
		{
			return (v / 1048576.0).ToString("0.#") + "M";
		}
		if (v >= 1024.0)
		{
			return (v / 1024.0).ToString("0") + "K";
		}
		return ((int)v).ToString();
	}

	public static string Prettify(string raw)
	{
		if (string.IsNullOrEmpty(raw))
		{
			return "";
		}
		string[] array = raw.Replace('_', '-').Split(new char[2] { '-', ' ' }, StringSplitOptions.RemoveEmptyEntries);
		StringBuilder stringBuilder = new StringBuilder();
		string[] array2 = array;
		foreach (string text in array2)
		{
			if (stringBuilder.Length > 0)
			{
				stringBuilder.Append(' ');
			}
			if (text.Length <= 4)
			{
				stringBuilder.Append(text.ToUpperInvariant());
			}
			else
			{
				stringBuilder.Append(char.ToUpperInvariant(text[0])).Append(text.Substring(1));
			}
		}
		return stringBuilder.ToString();
	}

	private static string FindBat(StrataConfig c)
	{
		try
		{
			string[] files = Directory.GetFiles(StrataDir, "run-*.bat");
			foreach (string text in files)
			{
				try
				{
					if (File.ReadAllText(text).IndexOf(Path.GetFileName(c.Path), StringComparison.OrdinalIgnoreCase) >= 0)
					{
						return text;
					}
				}
				catch
				{
				}
			}
		}
		catch
		{
		}
		return "";
	}

	public static ModelInfo ByKey(string key)
	{
		foreach (ModelInfo item in All)
		{
			if (item.Key == key)
			{
				return item;
			}
		}
		if (All.Count <= 0)
		{
			return null;
		}
		return All[0];
	}

	public static ModelInfo ByPort(int port)
	{
		foreach (ModelInfo item in All)
		{
			if (item.Port == port)
			{
				return item;
			}
		}
		return null;
	}
}
internal sealed class PayloadRunner
{
	private Process _proc;

	public bool Busy => _proc != null;

	public bool Run(string exe, string args, string workingDir, Action<string, StreamKind> onLine, Action<int> onExit, Action<string> onFail)
	{
		if (exe != null && exe.IndexOf('\\') >= 0 && !File.Exists(exe))
		{
			onFail("找不到程序：" + exe);
			return false;
		}
		if (Busy)
		{
			onFail("上一个任务还没结束。");
			return false;
		}
		try
		{
			ProcessStartInfo processStartInfo = new ProcessStartInfo(exe, args);
			processStartInfo.UseShellExecute = false;
			processStartInfo.CreateNoWindow = true;
			processStartInfo.WorkingDirectory = workingDir ?? Path.GetDirectoryName(exe);
			processStartInfo.RedirectStandardOutput = true;
			processStartInfo.RedirectStandardError = true;
			processStartInfo.RedirectStandardInput = true;
			processStartInfo.StandardOutputEncoding = Encoding.UTF8;
			processStartInfo.StandardErrorEncoding = Encoding.UTF8;
			try
			{
				processStartInfo.EnvironmentVariables["PYTHONIOENCODING"] = "utf-8";
				processStartInfo.EnvironmentVariables["PYTHONUNBUFFERED"] = "1";
			}
			catch
			{
			}
			Process p = new Process();
			p.StartInfo = processStartInfo;
			p.EnableRaisingEvents = true;
			p.OutputDataReceived += (object s, DataReceivedEventArgs e) =>
			{
				if (e.Data != null)
				{
					onLine(e.Data, StreamKind.Out);
				}
			};
			p.ErrorDataReceived += (object s, DataReceivedEventArgs e) =>
			{
				if (e.Data != null)
				{
					onLine(e.Data, StreamKind.Err);
				}
			};
			p.Exited += (object s, EventArgs e) =>
			{
				int obj3 = -1;
				try
				{
					obj3 = p.ExitCode;
				}
				catch
				{
				}
				Interlocked.Exchange(ref _proc, null);
				onExit(obj3);
			};
			_proc = p;
			p.Start();
			try
			{
				p.StandardInput.Close();
			}
			catch
			{
			}
			p.BeginOutputReadLine();
			p.BeginErrorReadLine();
			return true;
		}
		catch (Exception ex)
		{
			_proc = null;
			onFail(ex.Message);
			return false;
		}
	}

	public bool RunDetached(string exe, string args, string workingDir, Action<int> onExit, Action<string> onFail)
	{
		if (Busy)
		{
			onFail("上一个任务还没结束。");
			return false;
		}
		try
		{
			ProcessStartInfo processStartInfo = new ProcessStartInfo(exe, args);
			processStartInfo.UseShellExecute = false;
			processStartInfo.CreateNoWindow = true;
			processStartInfo.WorkingDirectory = workingDir ?? Path.GetDirectoryName(exe);
			try
			{
				processStartInfo.EnvironmentVariables["PYTHONIOENCODING"] = "utf-8";
				processStartInfo.EnvironmentVariables["PYTHONUNBUFFERED"] = "1";
			}
			catch
			{
			}
			Process p = new Process();
			p.StartInfo = processStartInfo;
			p.EnableRaisingEvents = true;
			p.Exited += (object s, EventArgs e) =>
			{
				int obj2 = -1;
				try
				{
					obj2 = p.ExitCode;
				}
				catch
				{
				}
				Interlocked.Exchange(ref _proc, null);
				onExit(obj2);
			};
			_proc = p;
			p.Start();
			return true;
		}
		catch (Exception ex)
		{
			_proc = null;
			onFail(ex.Message);
			return false;
		}
	}

	public void StopNow()
	{
		Process process = Interlocked.Exchange(ref _proc, null);
		if (process == null)
		{
			return;
		}
		try
		{
			if (!process.HasExited)
			{
				process.Kill();
			}
		}
		catch
		{
		}
	}
}
internal sealed class Monitor
{
	private struct MEMORYSTATUSEX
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

	private System.Threading.Timer _timer;

	private int _busy;

	private double _readTokens = -1.0;

	private DateTime _readAt = DateTime.MinValue;

	private DateTime _since = DateTime.MinValue;

	private ulong _prevIdle;

	private ulong _prevKernel;

	private ulong _prevUser;

	private float _cpu;

	private static readonly DateTime AppStart = DateTime.Now;

	private DateTime _lastTick = DateTime.MinValue;

	private double _totalReadGB;

	private double _totalWriteGB;

	private double _totalPcieGB;

	private PerformanceCounter _pcRead;

	private PerformanceCounter _pcWrite;

	private IntPtr _nvmlDev = IntPtr.Zero;

	private bool _nvmlTried;

	public string ApiBase = "";

	public string ApiKey = "strata-local-2026";

	private string _configModel = "\0";

	private double _cfgMaxOut;

	private double _cfgThink;

	[DllImport("nvml.dll", EntryPoint = "nvmlInit_v2")]
	private static extern int NvmlInit();

	[DllImport("nvml.dll", EntryPoint = "nvmlDeviceGetHandleByIndex_v2")]
	private static extern int NvmlHandle(uint index, out IntPtr device);

	[DllImport("nvml.dll", EntryPoint = "nvmlDeviceGetPcieThroughput")]
	private static extern int NvmlPcie(IntPtr device, int counter, out uint value);

	[DllImport("kernel32.dll")]
	private static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX lpBuffer);

	[DllImport("kernel32.dll", SetLastError = true)]
	private static extern bool GetSystemTimes(out ulong idle, out ulong kernel, out ulong user);

	public void Punch(Action<Snapshot> callback)
	{
		if (_timer == null)
		{
			Start(callback);
		}
		else
		{
			_timer.Change(0, 2000);
		}
	}

	public void Start(Action<Snapshot> callback)
	{
		_timer = new System.Threading.Timer((object s) =>
		{
			if (Interlocked.CompareExchange(ref _busy, 1, 0) != 0)
			{
				return;
			}
			try
			{
				callback(Probe());
			}
			catch
			{
			}
			finally
			{
				Interlocked.Exchange(ref _busy, 0);
			}
		}, null, 300, 2000);
	}

	private Snapshot Probe()
	{
		Snapshot snapshot = new Snapshot();
		snapshot.PortState = new bool[Strata.All.Count];
		for (int i = 0; i < Strata.All.Count; i++)
		{
			snapshot.PortState[i] = HealthOk(Strata.All[i].Port);
		}
		snapshot.ApiAuto = string.IsNullOrEmpty(ApiBase);
		string text = ResolveBase();
		snapshot.ApiBase = ((text != null) ? text : "");
		if (text != null)
		{
			ApplyStatus(snapshot, text);
		}
		ReadRate(snapshot);
		if (!snapshot.ApiOk)
		{
			snapshot.Running = false;
			for (int j = 0; j < Strata.All.Count; j++)
			{
				if (snapshot.PortState[j])
				{
					snapshot.Running = true;
					snapshot.RunningPort = Strata.All[j].Port;
					snapshot.RunningName = Strata.All[j].Name;
					break;
				}
			}
		}
		if (snapshot.Running)
		{
			if (_since == DateTime.MinValue)
			{
				_since = DateTime.Now;
			}
			snapshot.RunningSince = _since;
		}
		else
		{
			_since = DateTime.MinValue;
		}
		if (!snapshot.ApiOk)
		{
			Gpu(snapshot);
		}
		if (!snapshot.ApiOk)
		{
			Memory(snapshot);
		}
		Cpu(snapshot);
		Disk(snapshot);
		double dt = ((_lastTick == DateTime.MinValue) ? 0.0 : (DateTime.Now - _lastTick).TotalSeconds);
		_lastTick = DateTime.Now;
		DiskIo(snapshot, dt);
		Pcie(snapshot, dt);
		snapshot.TotalIoGB = _totalReadGB + _totalWriteGB;
		snapshot.TotalPcieGB = _totalPcieGB;
		snapshot.AppUptime = DateTime.Now - AppStart;
		snapshot.Updated = DateTime.Now;
		return snapshot;
	}

	private void ReadRate(Snapshot snap)
	{
		double num = ((snap.LivePromptRead > 0.0) ? snap.LivePromptRead : 0.0);
		DateTime now = DateTime.Now;
		if (num > 0.0 && _readAt != DateTime.MinValue && num >= _readTokens && now > _readAt)
		{
			double totalSeconds = (now - _readAt).TotalSeconds;
			if (totalSeconds > 0.05 && totalSeconds < 8.0)
			{
				snap.LiveReadTokS = (num - _readTokens) / totalSeconds;
			}
		}
		if (num > 0.0)
		{
			_readTokens = num;
			_readAt = now;
		}
		else
		{
			_readTokens = -1.0;
			_readAt = DateTime.MinValue;
		}
		if (snap.LiveReadTokS <= 0.0)
		{
			snap.LiveReadTokS = snap.LivePrefillTokS;
		}
	}

	private void DiskIo(Snapshot snap, double dt)
	{
		try
		{
			if (_pcRead == null)
			{
				_pcRead = new PerformanceCounter("PhysicalDisk", "Disk Read Bytes/sec", "_Total");
				_pcWrite = new PerformanceCounter("PhysicalDisk", "Disk Write Bytes/sec", "_Total");
				_pcRead.NextValue();
				_pcWrite.NextValue();
				snap.DiskIoOk = false;
				return;
			}
			float num = _pcRead.NextValue();
			float num2 = _pcWrite.NextValue();
			snap.DiskIoOk = true;
			snap.DiskReadKBs = num / 1024f;
			snap.DiskWriteKBs = num2 / 1024f;
			if (dt > 0.0)
			{
				_totalReadGB += (double)num * dt / 1073741824.0;
				_totalWriteGB += (double)num2 * dt / 1073741824.0;
			}
		}
		catch
		{
			snap.DiskIoOk = false;
		}
	}

	private void Pcie(Snapshot snap, double dt)
	{
		try
		{
			if (!_nvmlTried)
			{
				_nvmlTried = true;
				try
				{
					if (NvmlInit() == 0)
					{
						NvmlHandle(0u, out _nvmlDev);
					}
				}
				catch
				{
					_nvmlDev = IntPtr.Zero;
				}
			}
			if (_nvmlDev == IntPtr.Zero)
			{
				snap.PcieOk = false;
				return;
			}
			int num = NvmlPcie(_nvmlDev, 0, out var value);
			int num2 = NvmlPcie(_nvmlDev, 1, out var value2);
			if (num != 0 || num2 != 0)
			{
				snap.PcieOk = false;
				return;
			}
			snap.PcieOk = true;
			snap.PcieTxKBs = value;
			snap.PcieRxKBs = value2;
			if (dt > 0.0)
			{
				_totalPcieGB += (double)(value + value2) * 1024.0 * dt / 1073741824.0;
			}
		}
		catch
		{
			snap.PcieOk = false;
		}
	}

	private void Cpu(Snapshot snap)
	{
		try
		{
			if (!GetSystemTimes(out var idle, out var kernel, out var user))
			{
				snap.CpuPct = _cpu;
				return;
			}
			if (_prevKernel == 0L && _prevUser == 0L)
			{
				_prevIdle = idle;
				_prevKernel = kernel;
				_prevUser = user;
				snap.CpuPct = _cpu;
				return;
			}
			ulong num = idle - _prevIdle;
			ulong num2 = kernel - _prevKernel;
			ulong num3 = user - _prevUser;
			_prevIdle = idle;
			_prevKernel = kernel;
			_prevUser = user;
			ulong num4 = num2 + num3;
			if (num4 != 0L)
			{
				_cpu = (float)((double)(num4 - num) / (double)num4 * 100.0);
				if (_cpu < 0f)
				{
					_cpu = 0f;
				}
				if (_cpu > 100f)
				{
					_cpu = 100f;
				}
			}
			snap.CpuPct = _cpu;
		}
		catch
		{
			snap.CpuPct = _cpu;
		}
	}

	private static void Memory(Snapshot snap)
	{
		try
		{
			MEMORYSTATUSEX lpBuffer = new MEMORYSTATUSEX
			{
				dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX))
			};
			if (GlobalMemoryStatusEx(ref lpBuffer))
			{
				snap.RamTotal = (float)((double)lpBuffer.ullTotalPhys / 1073741824.0);
				snap.RamUsed = snap.RamTotal - (float)((double)lpBuffer.ullAvailPhys / 1073741824.0);
			}
		}
		catch
		{
		}
	}

	private static void Disk(Snapshot snap)
	{
		try
		{
			StringBuilder stringBuilder = new StringBuilder();
			string[] array = new string[2] { "D", "I" };
			foreach (string text in array)
			{
				try
				{
					DriveInfo driveInfo = new DriveInfo(text);
					if (driveInfo.IsReady)
					{
						if (stringBuilder.Length > 0)
						{
							stringBuilder.Append("  ·  ");
						}
						stringBuilder.Append(text).Append(" ").Append(((double)driveInfo.AvailableFreeSpace / 1073741824.0).ToString("0.#"))
							.Append("G");
					}
				}
				catch
				{
				}
			}
			snap.Disk = ((stringBuilder.Length > 0) ? stringBuilder.ToString() : "—");
		}
		catch
		{
			snap.Disk = "—";
		}
	}

	private static void Gpu(Snapshot snap)
	{
		snap.Gpus = new List<GpuReading>();
		try
		{
			using Process process = Process.Start(new ProcessStartInfo("nvidia-smi", "--query-gpu=name,utilization.gpu,memory.used,memory.total,temperature.gpu,power.draw,fan.speed --format=csv,noheader,nounits")
			{
				UseShellExecute = false,
				CreateNoWindow = true,
				RedirectStandardOutput = true,
				RedirectStandardError = true
			});
			string text = process.StandardOutput.ReadToEnd();
			if (!process.WaitForExit(2500))
			{
				try
				{
					process.Kill();
				}
				catch
				{
				}
				snap.GpuOk = false;
				snap.GpuName = "nvidia-smi 超时";
				return;
			}
			string[] array = (text ?? "").Split(new char[2] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
			List<GpuReading> list = new List<GpuReading>();
			foreach (string text2 in array)
			{
				string text3 = text2.Trim();
				if (text3.Length == 0)
				{
					continue;
				}
				string[] array2 = text3.Split(',');
				if (array2.Length < 7)
				{
					continue;
				}
				GpuReading gpuReading = new GpuReading();
				gpuReading.Index = list.Count;
				gpuReading.Name = array2[0].Trim();
				gpuReading.Util = ParseFloat(array2[1]);
				gpuReading.MemUsed = ParseFloat(array2[2]) / 1024f;
				gpuReading.MemTotal = ParseFloat(array2[3]) / 1024f;
				gpuReading.Temp = ParseFloat(array2[4]);
				gpuReading.Power = ParseFloat(array2[5]);
				gpuReading.Fan = ((array2[6].IndexOf("N/A", StringComparison.OrdinalIgnoreCase) >= 0) ? (-1f) : ParseFloat(array2[6]));
				list.Add(gpuReading);
			}
			if (list.Count == 0)
			{
				snap.GpuOk = false;
				snap.GpuName = "不可用";
				return;
			}
			ApplyGpuList(snap, list);
		}
		catch
		{
			snap.GpuOk = false;
			snap.GpuName = "不可用";
			snap.Gpus = new List<GpuReading>();
		}
	}

	// 多 GPU 汇总：利用率取均值、显存/功耗求和、温度取最高（与服务端 telemetry 的聚合口径一致）
	private static void ApplyGpuList(Snapshot snap, List<GpuReading> list)
	{
		snap.Gpus = list;
		if (list == null || list.Count == 0)
		{
			snap.GpuOk = false;
			return;
		}
		float util = 0f;
		float used = 0f;
		float total = 0f;
		float temp = 0f;
		float power = 0f;
		float fan = 0f;
		int fanCount = 0;
		StringBuilder stringBuilder = new StringBuilder();
		foreach (GpuReading item in list)
		{
			util += item.Util;
			used += item.MemUsed;
			total += item.MemTotal;
			temp = Math.Max(temp, item.Temp);
			power += item.Power;
			if (item.Fan >= 0f)
			{
				fan += item.Fan;
				fanCount++;
			}
			if (stringBuilder.Length > 0)
			{
				stringBuilder.Append(" + ");
			}
			stringBuilder.Append((item.Name.Length > 0) ? item.Name : "GPU");
		}
		snap.GpuOk = true;
		snap.GpuName = stringBuilder.ToString();
		snap.Util = util / list.Count;
		snap.MemUsed = used;
		snap.MemTotal = total;
		snap.Temp = temp;
		snap.Power = power;
		snap.Fan = ((fanCount > 0) ? (fan / fanCount) : (-1f));
	}

	// 解析服务端 /metrics 的 hardware.gpus（多卡时才有该数组）与 hardware_static.gpu_name
	private static void ApplyHardware(Snapshot snap, string body)
	{
		try
		{
			Match array = Regex.Match(body, "\"gpus\"\\s*:\\s*\\[(.*?)\\]", RegexOptions.Singleline);
			if (!array.Success)
			{
				return;
			}
			string text = Obj(body, "hardware_static");
			string text2 = ((text.Length > 0) ? FindStr(text, "gpu_name") : "");
			string[] array2 = text2.Split(new string[1] { " + " }, StringSplitOptions.None);
			List<GpuReading> list = new List<GpuReading>();
			foreach (Match item in Regex.Matches(array.Groups[1].Value, "\\{([^{}]*)\\}", RegexOptions.Singleline))
			{
				string text3 = item.Groups[1].Value;
				GpuReading gpuReading = new GpuReading();
				gpuReading.Index = (int)FindNum(text3, "index");
				gpuReading.Util = (float)FindNum(text3, "util");
				gpuReading.MemUsed = (float)(FindNum(text3, "mem_used") / 1073741824.0);
				gpuReading.MemTotal = (float)(FindNum(text3, "mem_total") / 1073741824.0);
				gpuReading.Temp = (float)FindNum(text3, "temp");
				gpuReading.Power = (float)FindNum(text3, "power");
				gpuReading.Fan = -1f;
				int count = list.Count;
				if (count < array2.Length)
				{
					gpuReading.Name = array2[count].Trim();
				}
				if (gpuReading.Name.Length == 0 && count < EnvScan.GpuNames.Count)
				{
					gpuReading.Name = EnvScan.GpuNames[count];
				}
				list.Add(gpuReading);
			}
			if (list.Count > 0)
			{
				list.Sort((GpuReading a, GpuReading b) => a.Index.CompareTo(b.Index));
				ApplyGpuList(snap, list);
			}
		}
		catch
		{
		}
	}

	// 解析服务端 /metrics 的 live.queue：正在排队等待模型回合的请求（客户端 IP、接口、模型、优先级、等待秒数）
	private static void ApplyQueue(Snapshot snap, string body)
	{
		snap.Queue = new List<QueueItem>();
		try
		{
			Match array = Regex.Match(body, "\"queue\"\\s*:\\s*\\[(.*?)\\]", RegexOptions.Singleline);
			if (!array.Success)
			{
				return;
			}
			foreach (Match item in Regex.Matches(array.Groups[1].Value, "\\{([^{}]*)\\}", RegexOptions.Singleline))
			{
				string text = item.Groups[1].Value;
				QueueItem queueItem = new QueueItem();
				queueItem.Ip = FindStr(text, "ip");
				queueItem.Path = FindStr(text, "path");
				queueItem.Model = FindStr(text, "model");
				queueItem.Priority = (int)FindNum(text, "priority");
				queueItem.WaitSeconds = FindNum(text, "wait_s");
				queueItem.Stream = FindBool(text, "stream");
				snap.Queue.Add(queueItem);
			}
		}
		catch
		{
			snap.Queue = new List<QueueItem>();
		}
	}

	// 解析服务端 /metrics 的 live.current：正在运行的请求（持有模型回合）及其已运行秒数
	private static void ApplyCurrent(Snapshot snap, string body)
	{
		snap.Current = null;
		try
		{
			Match match = Regex.Match(body, "\"current\"\\s*:\\s*\\{([^{}]*)\\}", RegexOptions.Singleline);
			if (!match.Success)
			{
				return;
			}
			string value = match.Groups[1].Value;
			RunningInfo runningInfo = new RunningInfo();
			runningInfo.Ip = FindStr(value, "ip");
			runningInfo.Path = FindStr(value, "path");
			runningInfo.Model = FindStr(value, "model");
			runningInfo.Priority = (int)FindNum(value, "priority");
			runningInfo.ElapsedSeconds = FindNum(value, "elapsed_s");
			runningInfo.Stream = FindBool(value, "stream");
			snap.Current = runningInfo;
		}
		catch
		{
			snap.Current = null;
		}
	}

	private static float ParseFloat(string s)
	{
		if (float.TryParse((s ?? "").Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
		{
			return result;
		}
		return 0f;
	}

	private string ResolveBase()
	{
		if (!string.IsNullOrEmpty(ApiBase))
		{
			return ApiBase.TrimEnd('/');
		}
		for (int i = 0; i < Strata.All.Count; i++)
		{
			int port = Strata.All[i].Port;
			if (HealthOk(port))
			{
				return "http://127.0.0.1:" + port;
			}
		}
		return null;
	}

	private void ApplyStatus(Snapshot snap, string baseUrl)
	{
		try
		{
			HttpWebRequest httpWebRequest = (HttpWebRequest)WebRequest.Create(baseUrl + "/v1/status");
			httpWebRequest.Proxy = null;
			httpWebRequest.Timeout = 1200;
			httpWebRequest.ReadWriteTimeout = 1200;
			httpWebRequest.Headers["Authorization"] = "Bearer " + ApiKey;
			string body;
			using (HttpWebResponse httpWebResponse = (HttpWebResponse)httpWebRequest.GetResponse())
			{
				using StreamReader streamReader = new StreamReader(httpWebResponse.GetResponseStream());
				body = streamReader.ReadToEnd();
			}
			snap.ApiOk = true;
			snap.ApiModel = FindStr(body, "model");
			snap.ApiEngine = FindStr(body, "engine");
			snap.ApiLoaded = FindBool(body, "loaded");
			snap.ApiUptimeS = FindNum(body, "uptime_s");
			string text = FindStr(body, "name");
			if (text.Length > 0)
			{
				snap.GpuOk = true;
				snap.GpuName = text;
			}
			snap.Util = (float)FindNum(body, "util_pct");
			snap.MemUsed = (float)(FindNum(body, "used_mib") / 1024.0);
			snap.MemTotal = (float)(FindNum(body, "total_mib") / 1024.0);
			snap.Temp = (float)FindNum(body, "temp_c");
			snap.Power = (float)FindNum(body, "power_w");
			snap.Fan = -1f;
			if (snap.GpuOk && (snap.Gpus == null || snap.Gpus.Count == 0))
			{
				snap.Gpus.Add(new GpuReading
				{
					Index = 0,
					Name = snap.GpuName,
					Util = snap.Util,
					MemUsed = snap.MemUsed,
					MemTotal = snap.MemTotal,
					Temp = snap.Temp,
					Power = snap.Power,
					Fan = -1f
				});
			}
			double num = FindNum(body, "used_gib");
			double num2 = FindNum(body, "total_gib");
			if (num2 > 0.0)
			{
				snap.RamUsed = (float)num;
				snap.RamTotal = (float)num2;
			}
			if (snap.ApiLoaded || snap.ApiModel.Length > 0)
			{
				snap.Running = true;
				snap.RunningName = snap.ApiModel;
				snap.RunningPort = PortOf(baseUrl);
			}
			string text2 = Obj(body, "last_timings");
			if (text2.Length > 0)
			{
				snap.LastTokens = FindNum(text2, "predicted_n");
				snap.LastTokS = FindNum(text2, "predicted_per_second");
				snap.LastPromptTokS = FindNum(text2, "prompt_per_second");
			}
			string text3 = Obj(body, "context");
			if (text3.Length > 0)
			{
				snap.CtxNative = FindNum(text3, "native");
				double ctxNative = FindNum(text3, "max_positions");
				if (snap.CtxNative <= 0.0)
				{
					snap.CtxNative = ctxNative;
				}
			}
			double num3 = FindNum(body, "cache_max_tokens");
			if (num3 > 0.0)
			{
				snap.CtxWindow = num3;
			}
			ApplyMetrics(snap, baseUrl);
		}
		catch
		{
			snap.ApiOk = false;
		}
	}

	private void ApplyMetrics(Snapshot snap, string baseUrl)
	{
		try
		{
			HttpWebRequest httpWebRequest = (HttpWebRequest)WebRequest.Create(baseUrl + "/metrics");
			httpWebRequest.Proxy = null;
			httpWebRequest.Timeout = 900;
			httpWebRequest.ReadWriteTimeout = 900;
			httpWebRequest.Headers["Authorization"] = "Bearer " + ApiKey;
			string body;
			using (HttpWebResponse httpWebResponse = (HttpWebResponse)httpWebRequest.GetResponse())
			{
				using StreamReader streamReader = new StreamReader(httpWebResponse.GetResponseStream());
				body = streamReader.ReadToEnd();
			}
			ApplyHardware(snap, body);
			ApplyQueue(snap, body);
			ApplyCurrent(snap, body);
			string text = Obj(body, "live");
			if (text.Length > 0)
			{
				snap.ApiLive = true;
				snap.LiveState = FindStr(text, "state");
				snap.LivePhase = FindStr(text, "phase");
				snap.LivePrompt = FindNum(text, "prompt_tokens");
				snap.LivePromptRead = FindNum(text, "prompt_read");
				snap.LivePromptTotal = FindNum(text, "prompt_total");
				snap.LiveGenerated = FindNum(text, "generated");
				snap.LiveMaxTokens = FindNum(text, "max_tokens");
				snap.LiveTokS = FindNum(text, "tok_s");
				snap.LiveElapsed = FindNum(text, "elapsed_s");
				snap.LiveQueued = FindNum(text, "queued");
				snap.LiveTokSMean = FindNum(text, "tok_s_mean");
				snap.LivePrefillTokS = FindNum(text, "prefill_tok_s_mean");
				snap.LiveWindowS = FindNum(text, "tok_s_window_s");
			}
			string text2 = Obj(body, "totals");
			if (text2.Length > 0)
			{
				snap.TotalRequests = FindNum(text2, "requests");
				snap.TotalPromptTokens = FindNum(text2, "prompt_tokens");
				snap.TotalCompletionTokens = FindNum(text2, "completion_tokens");
			}
			string text3 = Obj(body, "engine");
			if (text3.Length > 0)
			{
				double num = FindNum(text3, "max_context");
				if (num > 0.0)
				{
					snap.CtxWindow = num;
				}
				string text4 = FindStr(text3, "kv");
				if (text4.Length > 0)
				{
					snap.KvType = text4;
				}
				snap.KvResident = FindNum(text3, "kv_resident");
				double num2 = FindNum(text3, "answer_room");
				if (num2 > 0.0)
				{
					snap.MaxOutput = num2;
				}
				double num3 = FindNum(text3, "reasoning_budget_tokens");
				if (num3 > 0.0)
				{
					snap.ThinkBudget = num3;
				}
			}
			if (snap.CtxWindow <= 0.0)
			{
				snap.CtxWindow = snap.CtxNative;
			}
			if (snap.ApiModel != _configModel)
			{
				_configModel = snap.ApiModel;
				_cfgMaxOut = 0.0;
				_cfgThink = 0.0;
				FetchConfig(baseUrl);
			}
			if (snap.MaxOutput <= 0.0 && _cfgMaxOut > 0.0)
			{
				snap.MaxOutput = _cfgMaxOut;
			}
			if (snap.ThinkBudget <= 0.0 && _cfgThink > 0.0)
			{
				snap.ThinkBudget = _cfgThink;
			}
		}
		catch
		{
		}
	}

	private void FetchConfig(string baseUrl)
	{
		try
		{
			HttpWebRequest httpWebRequest = (HttpWebRequest)WebRequest.Create(baseUrl + "/config");
			httpWebRequest.Proxy = null;
			httpWebRequest.Timeout = 1200;
			httpWebRequest.ReadWriteTimeout = 1200;
			httpWebRequest.Headers["Authorization"] = "Bearer " + ApiKey;
			string body;
			using (HttpWebResponse httpWebResponse = (HttpWebResponse)httpWebRequest.GetResponse())
			{
				using StreamReader streamReader = new StreamReader(httpWebResponse.GetResponseStream());
				body = streamReader.ReadToEnd();
			}
			double num = FindNum(body, "max_tokens");
			if (num > 0.0)
			{
				_cfgMaxOut = num;
			}
			double num2 = FindNum(body, "answer_room");
			if (num2 > 0.0 && _cfgMaxOut <= 0.0)
			{
				_cfgMaxOut = num2;
			}
			double num3 = FindNum(body, "reasoning_budget_tokens");
			if (num3 > 0.0)
			{
				_cfgThink = num3;
			}
		}
		catch
		{
		}
	}

	private static string Obj(string body, string key)
	{
		Match match = Regex.Match(body, "\"" + key + "\"\\s*:\\s*\\{(.*?)\\}", RegexOptions.Singleline);
		if (!match.Success)
		{
			return "";
		}
		return match.Groups[1].Value;
	}

	private static int PortOf(string url)
	{
		try
		{
			Uri uri = new Uri(url);
			return (uri.Port > 0) ? uri.Port : 80;
		}
		catch
		{
			return 0;
		}
	}

	private static string FindStr(string body, string key)
	{
		Match match = Regex.Match(body, "\"" + key + "\"\\s*:\\s*\"([^\"]*)\"");
		if (!match.Success)
		{
			return "";
		}
		return match.Groups[1].Value;
	}

	private static bool FindBool(string body, string key)
	{
		Match match = Regex.Match(body, "\"" + key + "\"\\s*:\\s*(true|false)");
		if (match.Success)
		{
			return match.Groups[1].Value == "true";
		}
		return false;
	}

	private static double FindNum(string body, string key)
	{
		Match match = Regex.Match(body, "\"" + key + "\"\\s*:\\s*(-?[0-9]+(?:\\.[0-9]+)?)");
		if (!match.Success)
		{
			return 0.0;
		}
		if (double.TryParse(match.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
		{
			return result;
		}
		return 0.0;
	}

	private static bool HealthOk(int port)
	{
		try
		{
			HttpWebRequest httpWebRequest = (HttpWebRequest)WebRequest.Create("http://127.0.0.1:" + port + "/health");
			httpWebRequest.Proxy = null;
			httpWebRequest.Timeout = 350;
			httpWebRequest.ReadWriteTimeout = 350;
			httpWebRequest.Headers["Authorization"] = "Bearer strata-local-2026";
			using HttpWebResponse httpWebResponse = (HttpWebResponse)httpWebRequest.GetResponse();
			using StreamReader streamReader = new StreamReader(httpWebResponse.GetResponseStream());
			string text = streamReader.ReadToEnd();
			return text.IndexOf("strata", StringComparison.OrdinalIgnoreCase) >= 0 && text.IndexOf("\"service\"", StringComparison.Ordinal) >= 0;
		}
		catch
		{
			return false;
		}
	}
}
internal sealed class EngineTail
{
	private readonly object _lock = new object();

	private System.Threading.Timer _timer;

	private string _path;

	private Action<string> _sink;

	private long _pos;

	private string _rest = "";

	public void Start(string path, Action<string> sink)
	{
		lock (_lock)
		{
			StopLocked();
			_path = path;
			_sink = sink;
			_rest = "";
			_pos = 0L;
			try
			{
				if (File.Exists(path))
				{
					_pos = new FileInfo(path).Length;
				}
			}
			catch
			{
				_pos = 0L;
			}
			_timer = new System.Threading.Timer((object s) =>
			{
				Tick();
			}, null, 500, 700);
		}
	}

	public void Stop()
	{
		lock (_lock)
		{
			StopLocked();
		}
	}

	private void StopLocked()
	{
		if (_timer != null)
		{
			try
			{
				_timer.Dispose();
			}
			catch
			{
			}
			_timer = null;
		}
		_path = null;
		_sink = null;
		_rest = "";
	}

	private void Tick()
	{
		string path;
		Action<string> sink;
		lock (_lock)
		{
			path = _path;
			sink = _sink;
		}
		if (path == null || sink == null)
		{
			return;
		}
		try
		{
			using FileStream fileStream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
			long length = fileStream.Length;
			long num;
			lock (_lock)
			{
				num = _pos;
			}
			if (length < num)
			{
				num = 0L;
			}
			if (length == num)
			{
				return;
			}
			fileStream.Seek(num, SeekOrigin.Begin);
			byte[] array = new byte[65536];
			int num2 = fileStream.Read(array, 0, array.Length);
			if (num2 <= 0)
			{
				return;
			}
			string text;
			lock (_lock)
			{
				text = _rest + Encoding.UTF8.GetString(array, 0, num2);
				_pos = num + num2;
			}
			int num3 = text.LastIndexOf('\n');
			if (num3 < 0)
			{
				lock (_lock)
				{
					_rest = text;
					return;
				}
			}
			string[] array2 = text.Substring(0, num3).Split('\n');
			lock (_lock)
			{
				_rest = text.Substring(num3 + 1);
			}
			string[] array3 = array2;
			for (int i = 0; i < array3.Length; i++)
			{
				string text2 = array3[i].TrimEnd('\r').TrimEnd();
				if (text2.Length != 0)
				{
					sink(text2);
				}
			}
		}
		catch
		{
		}
	}
}
internal static class Logs
{
	public static string For(string key)
	{
		foreach (StrataConfig config in EnvScan.Configs)
		{
			if (string.Equals(config.Key, key, StringComparison.OrdinalIgnoreCase) && config.Log.Length > 0)
			{
				return config.Log;
			}
		}
		try
		{
			string[] files = Directory.GetFiles(Strata.StrataDir, "strata-" + key + "*.log");
			if (files.Length != 0)
			{
				return files[0];
			}
		}
		catch
		{
		}
		return "";
	}
}
internal static class Diag
{
	public static bool PortUp(int port)
	{
		try
		{
			HttpWebRequest httpWebRequest = (HttpWebRequest)WebRequest.Create("http://127.0.0.1:" + port + "/health");
			httpWebRequest.Proxy = null;
			httpWebRequest.Timeout = 400;
			httpWebRequest.ReadWriteTimeout = 400;
			httpWebRequest.Headers["Authorization"] = "Bearer strata-local-2026";
			using HttpWebResponse httpWebResponse = (HttpWebResponse)httpWebRequest.GetResponse();
			using StreamReader streamReader = new StreamReader(httpWebResponse.GetResponseStream());
			string text = streamReader.ReadToEnd();
			return text.IndexOf("strata", StringComparison.OrdinalIgnoreCase) >= 0 && text.IndexOf("\"service\"", StringComparison.Ordinal) >= 0;
		}
		catch
		{
			return false;
		}
	}

	public static string GpuProbe()
	{
		try
		{
			using Process process = Process.Start(new ProcessStartInfo("nvidia-smi", "-L")
			{
				UseShellExecute = false,
				CreateNoWindow = true,
				RedirectStandardOutput = true,
				RedirectStandardError = true
			});
			string text = process.StandardOutput.ReadToEnd();
			string text2 = process.StandardError.ReadToEnd();
			if (!process.WaitForExit(2500))
			{
				try
				{
					process.Kill();
				}
				catch
				{
				}
				return "nvidia-smi 超时";
			}
			text = (text ?? "").Trim();
			text2 = (text2 ?? "").Trim();
			if (text.IndexOf("GPU", StringComparison.OrdinalIgnoreCase) >= 0)
			{
				return text.Replace("\r\n", "   ").Replace("\n", "   ");
			}
			if (text2.Length > 0)
			{
				string[] array = text2.Split(new char[2] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
				return (array.Length != 0) ? array[0].Trim() : "GPU 不可用";
			}
			return "未发现 GPU";
		}
		catch (Exception ex)
		{
			return "nvidia-smi 无法运行：" + ex.Message;
		}
	}

	public static string LastError(string logPath)
	{
		try
		{
			if (!File.Exists(logPath))
			{
				return "";
			}
			long length;
			using (FileStream fileStream = new FileStream(logPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
			{
				length = fileStream.Length;
			}
			long num = Math.Max(0L, length - 163840);
			byte[] array;
			using (FileStream fileStream2 = new FileStream(logPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
			{
				fileStream2.Seek(num, SeekOrigin.Begin);
				array = new byte[length - num];
				int num2;
				for (int i = 0; i < array.Length; i += num2)
				{
					if ((num2 = fileStream2.Read(array, i, array.Length - i)) <= 0)
					{
						break;
					}
				}
			}
			string[] array2 = Encoding.UTF8.GetString(array).Split('\n');
			int num3 = -1;
			string text = "";
			for (int j = 0; j < array2.Length; j++)
			{
				string text2 = array2[j].TrimStart();
				if (text2.StartsWith("[strata] ", StringComparison.Ordinal) && text2.Length >= 20)
				{
					string text3 = text2.Substring(9, 10);
					if (text3.Length == 10 && text3[4] == '-' && text3[7] == '-')
					{
						num3 = j;
						text = text3;
					}
				}
			}
			if (num3 < 0 || text != DateTime.Now.ToString("yyyy-MM-dd"))
			{
				return "";
			}
			int num4 = -1;
			for (int k = num3; k < array2.Length; k++)
			{
				if (array2[k].IndexOf("ready: http", StringComparison.OrdinalIgnoreCase) >= 0)
				{
					num4 = k;
				}
			}
			string result = "";
			int num5 = -1;
			for (int num6 = array2.Length - 1; num6 >= num3; num6--)
			{
				string text4 = array2[num6].Trim();
				if (text4.Length >= 12 && text4.IndexOf("no error", StringComparison.OrdinalIgnoreCase) < 0 && (text4.IndexOf("cannot pin", StringComparison.OrdinalIgnoreCase) >= 0 || text4.IndexOf("EngineDied", StringComparison.OrdinalIgnoreCase) >= 0 || text4.IndexOf("exited before it was ready", StringComparison.OrdinalIgnoreCase) >= 0 || text4.IndexOf("Traceback (most recent call last)", StringComparison.OrdinalIgnoreCase) >= 0))
				{
					result = text4;
					num5 = num6;
					break;
				}
			}
			if (num5 <= num4)
			{
				return "";
			}
			return result;
		}
		catch
		{
			return "";
		}
	}
}
internal sealed class MonitorPanel : Control
{
	private const int N = 48;

	private Snapshot _snap = new Snapshot();

	private readonly float[] _util = new float[48];

	private readonly float[] _vram = new float[48];

	private readonly float[] _pcie = new float[48];

	private readonly float[] _disk = new float[48];

	private int _count;

	private int _head;

	private float _pcieMax = 8f;

	private float _diskMax = 32f;

	public MonitorPanel()
	{
		SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, value: true);
		BackColor = Theme.Card;
	}

	public void Push(Snapshot s)
	{
		_snap = s;
		_head = (_head + 1) % 48;
		_util[_head] = (s.GpuOk ? s.Util : 0f);
		_vram[_head] = ((s.GpuOk && s.MemTotal > 0f) ? (s.MemUsed / s.MemTotal * 100f) : 0f);
		_pcie[_head] = (s.PcieOk ? ((s.PcieRxKBs + s.PcieTxKBs) / 1024f) : 0f);
		_disk[_head] = (s.DiskIoOk ? ((s.DiskReadKBs + s.DiskWriteKBs) / 1024f) : 0f);
		if (_count < 48)
		{
			_count++;
		}
		_pcieMax = Math.Max(8f, Max(_pcie) * 1.25f);
		_diskMax = Math.Max(32f, Max(_disk) * 1.25f);
		Invalidate();
	}

	private float Max(float[] a)
	{
		float num = 0f;
		for (int i = 0; i < _count; i++)
		{
			int num2 = (_head - i + 96) % 48;
			if (a[num2] > num)
			{
				num = a[num2];
			}
		}
		return num;
	}

	private static int S(int v)
	{
		return Theme.Px(v);
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics graphics = e.Graphics;
		graphics.SmoothingMode = SmoothingMode.AntiAlias;
		graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
		int num = Width;
		int num2 = Height;
		int num3 = S(4);
		int num4 = DrawLive(graphics, num3, num);
		int num5 = S(30);
		int num6 = S(8);
		int num7 = (num - num3 * 2 - num6) / 2;
		int num8 = num4 + S(5);
		int num9 = num8 + num5 + S(4);
		bool multi = _snap.Gpus != null && _snap.Gpus.Count > 1;
		DrawChart(graphics, new Rectangle(num3, num8, num7, num5), _util, 100f, multi ? "GPU 均值" : "GPU", _snap.GpuOk ? $"{_snap.Util:0}%" : "—", Theme.Accent);
		DrawChart(graphics, new Rectangle(num3 + num7 + num6, num8, num7, num5), _vram, 100f, multi ? "显存 合计" : "显存", (_snap.GpuOk && _snap.MemTotal > 0f) ? $"{_snap.MemUsed:0.0}/{_snap.MemTotal:0} GB" : "—", Theme.Engine);
		DrawChart(graphics, new Rectangle(num3, num9, num7, num5), _pcie, _pcieMax, "PCIe", _snap.PcieOk ? $"{(_snap.PcieRxKBs + _snap.PcieTxKBs) / 1024f:0.0} MB/s" : "—", Color.FromArgb(155, 139, 214));
		DrawChart(graphics, new Rectangle(num3 + num7 + num6, num9, num7, num5), _disk, _diskMax, "磁盘", _snap.DiskIoOk ? $"{(_snap.DiskReadKBs + _snap.DiskWriteKBs) / 1024f:0.0} MB/s" : "—", Color.FromArgb(111, 198, 176));
		// 每张 GPU 的读数 + 排队请求列表（按可用高度自适应，空间不够时截断并标注“另有 N 个”）
		int listTop = num9 + num5 + S(6);
		int bottomH = S(18) * 3 + S(16) + S(3);
		int bottomTop = num2 - bottomH;
		int listHeight = bottomTop - listTop - S(2);
		if (listHeight > 0)
		{
			DrawLists(graphics, num3, listTop, num - num3 * 2, listHeight);
		}
		int num10 = S(18);
		int num11 = (num - num3 * 2 - num10) / 2;
		int num12 = bottomTop;
		DrawMetric(graphics, num3, num12, "内存", $"{_snap.RamUsed:0.0} / {_snap.RamTotal:0.0} GB", Theme.Text);
		DrawMetric(graphics, num3 + num11 + num10, num12, "CPU", $"{_snap.CpuPct:0}%", Theme.Text);
		num12 += S(18);
		string val3 = ((_snap.PcieOk && _snap.DiskIoOk) ? $"累计 IO {_snap.TotalIoGB:0.0} GB   PCIe {_snap.TotalPcieGB:0.00} GB" : "累计 IO —");
		DrawMetric(graphics, num3, num12, "磁盘", _snap.Disk, Theme.Text);
		DrawMetric(graphics, num3 + num11 + num10, num12, "累计", val3, Theme.Muted);
		num12 += S(18);
		string val4;
		if (_snap.ApiOk)
		{
			val4 = (_snap.ApiAuto ? "自适应 · " : "指定 · ") + _snap.ApiBase.Replace("http://", "");
		}
		else
		{
			val4 = (_snap.ApiAuto ? "自适应 · 未连接（本地采样）" : ("指定 · " + _snap.ApiBase.Replace("http://", "") + "（未连接）"));
		}
		DrawMetric(graphics, num3, num12, "接口", val4, _snap.ApiOk ? Theme.Ok : Theme.Warn);
		num12 += S(18);
		string text = "";
		for (int i = 0; i < Strata.All.Count; i++)
		{
			ModelInfo modelInfo = Strata.All[i];
			bool flag = _snap.PortState != null && i < _snap.PortState.Length && _snap.PortState[i];
			if (i > 0)
			{
				text += "    ";
			}
			text = text + (flag ? "● " : "○ ") + modelInfo.Port;
		}
		TextRenderer.DrawText(graphics, text, Theme.UiSmall, new Rectangle(num3, num12, num - num3 * 2 - S(104), S(16)), Theme.Muted, TextFormatFlags.EndEllipsis | TextFormatFlags.VerticalCenter);
		TextRenderer.DrawText(graphics, "更新 " + _snap.Updated.ToString("HH:mm:ss"), Theme.UiSmall, new Rectangle(num - num3 - S(98), num12, S(98), S(16)), Color.FromArgb(90, 98, 110), TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
	}

	private static bool IsRunningState(string state)
	{
		string text = (state ?? "").ToLowerInvariant();
		return text.IndexOf("read", StringComparison.Ordinal) >= 0 || text.IndexOf("prefill", StringComparison.Ordinal) >= 0 || text.IndexOf("generat", StringComparison.Ordinal) >= 0 || text.IndexOf("answer", StringComparison.Ordinal) >= 0;
	}

	private void DrawLists(Graphics g, int pad, int y, int w, int h)
	{
		int num = S(15);
		if (num <= 0)
		{
			num = 15;
		}
		List<string> list = new List<string>();
		List<string> list2 = new List<string>();
		List<string> list3 = new List<string>();
		// 正在运行的请求（蓝色），带已运行时间
		if (_snap.Current != null)
		{
			RunningInfo running = _snap.Current;
			string text = "运行中 " + ((running.Ip.Length > 0) ? running.Ip : "?") + "  " + ((running.Path.Length > 0) ? running.Path : "-") + "  已运行 " + running.ElapsedSeconds.ToString("0.#") + "s";
			if (running.Model.Length > 0)
			{
				text = text + "  " + running.Model;
			}
			if (running.Priority > 0)
			{
				text = text + "  P" + running.Priority;
			}
			if (running.Stream)
			{
				text += " 流式";
			}
			list3.Add(text);
		}
		else if (_snap.ApiOk && IsRunningState(_snap.LiveState))
		{
			string text2 = "运行中  " + ((_snap.ApiModel.Length > 0) ? _snap.ApiModel : "当前请求") + "  已运行 " + _snap.LiveElapsed.ToString("0.#") + "s";
			list3.Add(text2);
		}
		if (_snap.Queue != null && _snap.Queue.Count > 0)
		{
			foreach (QueueItem item in _snap.Queue)
			{
				string text3 = "排队 " + ((item.Ip.Length > 0) ? item.Ip : "?") + "  " + ((item.Path.Length > 0) ? item.Path : "-") + "  等待 " + item.WaitSeconds.ToString("0.#") + "s";
				if (item.Model.Length > 0)
				{
					text3 = text3 + "  " + item.Model;
				}
				if (item.Priority > 0)
				{
					text3 = text3 + "  P" + item.Priority;
				}
				if (item.Stream)
				{
					text3 += " 流式";
				}
				list.Add(text3);
			}
		}
		else if (_snap.LiveQueued > 0.5)
		{
			list.Add("排队中 · " + _snap.LiveQueued.ToString("0") + " 个请求等待（服务端未提供明细）");
		}
		if (_snap.Gpus != null && _snap.Gpus.Count > 0)
		{
			foreach (GpuReading gpu in _snap.Gpus)
			{
				string text4 = $"GPU {gpu.Index}  {gpu.Util:0}%  显存 {gpu.MemUsed:0.0}/{gpu.MemTotal:0.0} GB  {gpu.Temp:0}°C  {gpu.Power:0}W";
				if (gpu.Fan >= 0f)
				{
					text4 = text4 + $"  风扇 {gpu.Fan:0}%";
				}
				list2.Add(text4);
			}
		}
		else if (_snap.GpuOk)
		{
			string text5 = $"GPU  {_snap.Util:0}%  显存 {_snap.MemUsed:0.0}/{_snap.MemTotal:0.0} GB  {_snap.Temp:0}°C  {_snap.Power:0}W";
			if (_snap.Fan >= 0f)
			{
				text5 = text5 + $"  风扇 {_snap.Fan:0}%";
			}
			list2.Add(text5);
		}
		else
		{
			list2.Add("GPU " + ((_snap.GpuName.Length > 0) ? _snap.GpuName : "不可用"));
		}
		int num2 = h / num;
		if (num2 <= 0)
		{
			return;
		}
		// 分配可见行：正在运行优先，其次排队，再 GPU（空间不足时截断并标注“另有”）
		int num3 = Math.Min(list3.Count, num2);
		int num4 = num2 - num3;
		if (num4 < 0)
		{
			num4 = 0;
		}
		int num5 = 0;
		int num6 = 0;
		if (num4 > 0)
		{
			if (list.Count > 0 && list2.Count > 0)
			{
				num6 = Math.Min(list2.Count, Math.Max(1, num4 - 1));
				if (num6 > num4)
				{
					num6 = num4;
				}
				num4 -= num6;
				num5 = Math.Min(list.Count, num4);
				num4 -= num5;
				if (num4 > 0 && num6 < list2.Count)
				{
					int num7 = Math.Min(list2.Count - num6, num4);
					num6 += num7;
					num4 -= num7;
				}
				if (num4 > 0 && num5 < list.Count)
				{
					int num8 = Math.Min(list.Count - num5, num4);
					num5 += num8;
					num4 -= num8;
				}
			}
			else if (list2.Count > 0)
			{
				num6 = Math.Min(list2.Count, num4);
				num4 -= num6;
			}
			else if (list.Count > 0)
			{
				num5 = Math.Min(list.Count, num4);
				num4 -= num5;
			}
		}
		int num9 = y;
		for (int i = 0; i < num3; i++)
		{
			string text6 = list3[i];
			if (i == num3 - 1 && num5 == 0 && list.Count > 0)
			{
				text6 = text6 + "  …另有 " + list.Count + " 个排队";
			}
			TextRenderer.DrawText(g, text6, Theme.UiSmall, new Rectangle(pad, num9, w, num), Color.FromArgb(108, 156, 245), TextFormatFlags.EndEllipsis | TextFormatFlags.VerticalCenter);
			num9 += num;
		}
		for (int j = 0; j < num5; j++)
		{
			string text7 = list[j];
			if (j == num5 - 1 && num5 < list.Count)
			{
				text7 = text7 + "  …另有 " + (list.Count - num5) + " 个排队";
			}
			TextRenderer.DrawText(g, text7, Theme.UiSmall, new Rectangle(pad, num9, w, num), Theme.Warn, TextFormatFlags.EndEllipsis | TextFormatFlags.VerticalCenter);
			num9 += num;
		}
		for (int k = 0; k < num6; k++)
		{
			string text8 = list2[k];
			if (k == num6 - 1 && num6 < list2.Count)
			{
				text8 = text8 + "  …另有 " + (list2.Count - num6) + " 张 GPU";
			}
			TextRenderer.DrawText(g, text8, Theme.UiSmall, new Rectangle(pad, num9, w, num), Theme.Text, TextFormatFlags.EndEllipsis | TextFormatFlags.VerticalCenter);
			num9 += num;
		}
	}

	private int DrawLive(Graphics g, int pad, int w)
	{
		int num = 0;
		if (_snap.LiveState.Length > 0)
		{
			_snap.LiveState.Equals("idle", StringComparison.OrdinalIgnoreCase);
		}
		string text = (_snap.LiveState ?? "").ToLowerInvariant();
		int num2 = 0;
		if (!_snap.ApiOk)
		{
			num2 = -1;
		}
		else if (text.IndexOf("error", StringComparison.Ordinal) >= 0 || text.IndexOf("fail", StringComparison.Ordinal) >= 0)
		{
			num2 = 4;
		}
		else if (text.IndexOf("prefill", StringComparison.Ordinal) >= 0 || text.IndexOf("read", StringComparison.Ordinal) >= 0)
		{
			num2 = 1;
		}
		else if (text.IndexOf("answer", StringComparison.Ordinal) >= 0 || text.IndexOf("generat", StringComparison.Ordinal) >= 0)
		{
			num2 = 2;
		}
		else if (text.IndexOf("queue", StringComparison.Ordinal) >= 0 || _snap.LiveQueued > 0.0 || (_snap.Queue != null && _snap.Queue.Count > 0))
		{
			num2 = 3;
		}
		if (num2 == 0 && _snap.LiveState.Length == 0 && _snap.LiveTokS > 0.0 && _snap.LiveGenerated > 0.0)
		{
			num2 = 2;
		}
		if (num2 == 0 && _snap.LiveState.Length == 0 && _snap.LiveTokS > 0.0 && _snap.LiveGenerated <= 0.0 && _snap.LivePromptTotal > 0.0)
		{
			num2 = 1;
		}
		bool queueActive = _snap.ApiOk && (_snap.LiveQueued > 0.0 || (_snap.Queue != null && _snap.Queue.Count > 0));
		Color[] array = new Color[5]
		{
			Theme.Ok,
			Color.FromArgb(108, 156, 245),
			Color.FromArgb(95, 208, 200),
			Theme.Warn,
			Theme.Err
		};
		string[] array2 = new string[5] { "空闲", "正在读取", "正在生成", "排队中", "错误" };
		int[] array3 = new int[array2.Length];
		int num3 = 0;
		for (int i = 0; i < array2.Length; i++)
		{
			array3[i] = TextRenderer.MeasureText(array2[i], Theme.UiSmall).Width + S(24);
			num3 += array3[i] + S(6);
		}
		bool flag = S(70) + num3 > w - pad * 2;
		if (flag)
		{
			TextRenderer.DrawText(g, "模型状态", Theme.UiBold, new Rectangle(pad, num, S(80), S(18)), Theme.Text, TextFormatFlags.VerticalCenter);
			num += S(20);
		}
		else
		{
			TextRenderer.DrawText(g, "模型状态", Theme.UiBold, new Rectangle(pad, num + S(2), S(64), S(18)), Theme.Text, TextFormatFlags.VerticalCenter);
		}
		int num4 = (flag ? pad : (pad + S(70)));
		for (int j = 0; j < array2.Length; j++)
		{
			num4 += DrawChip(g, num4, num + S(1), array2[j], array[j], num2 == j || (j == 3 && queueActive), array3[j]) + S(6);
		}
		num += S(22);
		double num5 = ((_snap.LivePromptRead > 0.0) ? _snap.LivePromptRead : _snap.LivePrompt);
		double numQueued = Math.Max(_snap.LiveQueued, (_snap.Queue != null) ? _snap.Queue.Count : 0);
		string text2 = ((!_snap.ApiOk) ? "接口未连接（本地采样）" : (num2 switch
		{
			4 => "请求失败：" + ((_snap.LivePhase.Length > 0) ? _snap.LivePhase : "见控制台日志"), 
			3 => (numQueued > 1.0) ? ("排队中 · " + numQueued.ToString("0") + " 个请求等待") : "排队中 · 等待空闲", 
			1 => "正在读取 " + Num(num5) + "/" + Num(_snap.LivePromptTotal), 
			2 => "正在生成 " + Num(_snap.LiveGenerated) + "/" + Num(_snap.LiveMaxTokens), 
			_ => _snap.ApiOk ? "等待请求" : "—", 
		}));
		string text3 = text2;
		TextRenderer.DrawText(g, text3, Theme.UiSmall, new Rectangle(pad, num, w - S(240), S(18)), Theme.Muted, TextFormatFlags.EndEllipsis | TextFormatFlags.VerticalCenter);
		string text4 = "";
		if (_snap.LastTokS > 0.0)
		{
			text4 = "上次 读 " + TokS(_snap.LastPromptTokS) + " · 思 " + TokS(_snap.LastTokS);
		}
		else if (_snap.TotalRequests > 0.0)
		{
			text4 = $"累计 {_snap.TotalRequests:0} 次请求";
		}
		if (text4.Length > 0)
		{
			TextRenderer.DrawText(g, text4, Theme.UiSmall, new Rectangle(w - S(240), num, S(236), S(18)), Color.FromArgb(110, 119, 133), TextFormatFlags.EndEllipsis | TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
		}
		num += S(19);
		double val = 0.0;
		if (num2 == 1 && _snap.LivePromptTotal > 0.0)
		{
			val = num5 / _snap.LivePromptTotal;
		}
		else if (num2 == 2)
		{
			double num6 = ((_snap.LiveMaxTokens > 0.0) ? _snap.LiveMaxTokens : Math.Max(1.0, _snap.CtxWindow - _snap.LivePromptTotal));
			val = _snap.LiveGenerated / ((num6 > 0.0) ? num6 : 1.0);
		}
		val = Math.Max(0.0, Math.Min(1.0, val));
		Rectangle r = new Rectangle(pad, num + S(3), w - pad * 2, S(4));
		Theme.FillRound(g, r, S(2), Color.FromArgb(44, 49, 59));
		if (val > 0.0)
		{
			int num7 = (int)((double)r.Width * val);
			if (num7 < S(2))
			{
				num7 = S(2);
			}
			Color color = ((num2 == 2) ? array[2] : array[1]);
			Theme.FillRound(g, new Rectangle(r.X, r.Y, num7, r.Height), S(2), color);
		}
		int num8 = num + S(11);
		double num9 = 0.0;
		num9 = num2 switch
		{
			1 => (_snap.LivePromptRead > 0.0) ? _snap.LivePromptRead : _snap.LivePrompt, 
			2 => ((_snap.LivePromptTotal > 0.0) ? _snap.LivePromptTotal : _snap.LivePrompt) + _snap.LiveGenerated, 
			_ => (_snap.LivePromptTotal > 0.0) ? (_snap.LivePromptTotal + _snap.LiveGenerated) : 0.0, 
		};
		double num10 = ((_snap.CtxWindow > 0.0) ? _snap.CtxWindow : _snap.CtxNative);
		double num11 = ((num10 > 0.0) ? Math.Max(0.0, Math.Min(1.0, num9 / num10)) : 0.0);
		string text5 = "上下文 KV " + Num(num9) + " / " + ((num10 > 0.0) ? Num(num10) : "—") + "（" + (num11 * 100.0).ToString("0") + "%）";
		if (_snap.KvResident > 0.0 && _snap.KvType.Length > 0)
		{
			text5 = text5 + "  ·  KV " + _snap.KvType + " 常驻 " + Tok(_snap.KvResident);
		}
		TextRenderer.DrawText(g, text5, Theme.UiSmall, new Rectangle(pad, num8, w - pad * 2, S(14)), Color.FromArgb(110, 119, 133), TextFormatFlags.EndEllipsis | TextFormatFlags.VerticalCenter);
		num8 += S(15);
		Rectangle r2 = new Rectangle(pad, num8, w - pad * 2, S(4));
		Theme.FillRound(g, r2, S(2), Color.FromArgb(44, 49, 59));
		if (num11 > 0.0)
		{
			int num12 = (int)((double)r2.Width * num11);
			if (num12 < S(2))
			{
				num12 = S(2);
			}
			Color color2;
			if (num11 >= 0.9)
			{
				color2 = Theme.Err;
			}
			else
			{
				color2 = ((num11 >= 0.7) ? Theme.Warn : Color.FromArgb(111, 198, 176));
			}
			Theme.FillRound(g, new Rectangle(r2.X, r2.Y, num12, r2.Height), S(2), color2);
		}
		num8 += S(9);
		string text6 = "读取 " + TokS(_snap.LiveReadTokS) + " 词元/秒   ·   思考 " + TokS(_snap.LiveTokS) + " 词元/秒";
		if (_snap.LiveTokSMean > 0.0)
		{
			text6 = text6 + "（均值 " + TokS(_snap.LiveTokSMean) + "）";
		}
		TextRenderer.DrawText(g, text6, Theme.UiSmall, new Rectangle(pad, num8, w - pad * 2, S(16)), Color.FromArgb(158, 167, 180), TextFormatFlags.EndEllipsis | TextFormatFlags.VerticalCenter);
		num8 += S(18);
		string[] array4 = SettingsLines();
		for (int k = 0; k < array4.Length; k++)
		{
			TextRenderer.DrawText(g, array4[k], Theme.UiSmall, new Rectangle(pad, num8 + k * S(16), w - pad * 2, S(16)), Color.FromArgb(110, 119, 133), TextFormatFlags.EndEllipsis | TextFormatFlags.VerticalCenter);
		}
		return num8 + array4.Length * S(16) + S(3);
	}

	private static string TokS(double v)
	{
		if (!(v > 0.0))
		{
			return "—";
		}
		return v.ToString("0.0");
	}

	private static string Num(double v)
	{
		if (v <= 0.0)
		{
			return "0";
		}
		if (v >= 10000.0)
		{
			return (v / 1000.0).ToString("0.#") + "k";
		}
		return v.ToString("N0");
	}

	private static string Tok(double v)
	{
		if (v <= 0.0)
		{
			return "—";
		}
		if (v >= 1000000.0)
		{
			return (v / 1000000.0).ToString("0.0") + "M";
		}
		if (v >= 1000.0)
		{
			return (v / 1000.0).ToString("0") + "k";
		}
		return v.ToString("0");
	}

	private string[] SettingsLines()
	{
		List<string> list = new List<string>();
		List<string> list2 = new List<string>();
		if (_snap.CtxWindow > 0.0 || _snap.CtxNative > 0.0)
		{
			string text = "上下文 " + Tok((_snap.CtxWindow > 0.0) ? _snap.CtxWindow : _snap.CtxNative);
			if (_snap.CtxWindow > 0.0 && _snap.CtxNative > 0.0 && Math.Abs(_snap.CtxWindow - _snap.CtxNative) > 1.0)
			{
				text = text + "（原生 " + Tok(_snap.CtxNative) + "）";
			}
			list.Add(text);
		}
		if (!string.IsNullOrEmpty(_snap.KvType))
		{
			string text2 = "KV " + _snap.KvType;
			if (_snap.KvResident > 0.0)
			{
				text2 = text2 + " 常驻 " + Tok(_snap.KvResident);
			}
			list.Add(text2);
		}
		if (_snap.MaxOutput > 0.0)
		{
			list2.Add("输出上限 " + Tok(_snap.MaxOutput));
		}
		if (_snap.ThinkBudget > 0.0)
		{
			list2.Add("思考预算 " + Tok(_snap.ThinkBudget));
		}
		if (list.Count == 0 && list2.Count == 0)
		{
			return new string[1] { "模型设置： —" };
		}
		string text3 = "模型设置： " + ((list.Count > 0) ? string.Join(" · ", list.ToArray()) : "—");
		if (list2.Count == 0)
		{
			return new string[1] { text3 };
		}
		return new string[2]
		{
			text3,
			"\u3000\u3000\u3000\u3000\u3000 " + string.Join(" · ", list2.ToArray())
		};
	}

	private int DrawChip(Graphics g, int x, int y, string label, Color color, bool active, int w)
	{
		int num = S(18);
		Rectangle r = new Rectangle(x, y, w, num);
		Color color2 = (active ? Color.FromArgb(34, color) : Color.FromArgb(18, color));
		Theme.FillRound(g, r, num / 2, color2);
		if (active)
		{
			Theme.StrokeRound(g, r, num / 2, Color.FromArgb(120, color));
		}
		using (SolidBrush brush = new SolidBrush(active ? color : Color.FromArgb(138, color)))
		{
			g.FillEllipse(brush, new Rectangle(r.X + S(8), r.Y + num / 2 - S(3), S(6), S(6)));
		}
		TextRenderer.DrawText(g, label, Theme.UiSmall, new Rectangle(r.X + S(18), r.Y, w - S(22), num), active ? color : Color.FromArgb(150, 160, 174), TextFormatFlags.VerticalCenter);
		return w;
	}

	private static string StateText(string state, string phase)
	{
		string text = state;
		if (text.Equals("prefill", StringComparison.OrdinalIgnoreCase))
		{
			text = "预填充 prefill";
		}
		else if (text.Equals("answer", StringComparison.OrdinalIgnoreCase) || text.Equals("generating", StringComparison.OrdinalIgnoreCase))
		{
			text = "生成中 answer";
		}
		else if (text.Equals("loading", StringComparison.OrdinalIgnoreCase))
		{
			text = "加载中";
		}
		if (!string.IsNullOrEmpty(phase) && !phase.Equals("none", StringComparison.OrdinalIgnoreCase))
		{
			text = text + " · " + phase;
		}
		if (text.Length > 0)
		{
			text = char.ToUpperInvariant(text[0]) + text.Substring(1);
		}
		return text;
	}

	private void DrawBarRow(Graphics g, int pad, int y, int w, string label, double frac, string text, Color color)
	{
		int num = S(30);
		int num2 = S(96);
		int num3 = pad + num;
		int num4 = w - pad * 2 - num - num2 - S(8);
		if (num4 < S(20))
		{
			num4 = S(20);
		}
		Rectangle r = new Rectangle(num3, y + S(5), num4, S(7));
		Theme.FillRound(g, r, S(4), Theme.CardAlt);
		if (frac > 0.0)
		{
			int num5 = (int)((double)r.Width * Math.Min(1.0, frac));
			if (num5 < S(2))
			{
				num5 = S(2);
			}
			Theme.FillRound(g, new Rectangle(r.X, r.Y, num5, r.Height), S(4), color);
		}
		TextRenderer.DrawText(g, label, Theme.UiSmall, new Rectangle(pad, y, num, S(16)), Color.FromArgb(110, 119, 133), TextFormatFlags.VerticalCenter);
		TextRenderer.DrawText(g, text, Theme.UiSmall, new Rectangle(w - pad - num2, y, num2, S(16)), Theme.Muted, TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
	}

	private void DrawChart(Graphics g, Rectangle box, float[] data, float max, string title, string value, Color color)
	{
		Theme.FillRound(g, box, S(8), Theme.CardAlt);
		TextRenderer.DrawText(g, title, Theme.UiSmall, new Rectangle(box.X + S(8), box.Y + S(1), box.Width - S(96), S(14)), Theme.Muted, TextFormatFlags.VerticalCenter);
		TextRenderer.DrawText(g, value, Theme.UiSmall, new Rectangle(box.Right - S(102), box.Y + S(1), S(94), S(14)), color, TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
		Rectangle rectangle = new Rectangle(box.X + S(8), box.Y + S(15), box.Width - S(16), box.Height - S(21));
		if (rectangle.Width < 10 || rectangle.Height < 5)
		{
			return;
		}
		if (max <= 0f)
		{
			max = 1f;
		}
		int count = _count;
		if (count < 1)
		{
			return;
		}
		if (count < 2)
		{
			float num = Math.Max(0f, Math.Min(max, data[_head]));
			int num2 = rectangle.Bottom - (int)(num / max * (float)(rectangle.Height - 1));
			using Pen pen = new Pen(Color.FromArgb(110, color), Math.Max(1f, S(1)));
			g.DrawLine(pen, rectangle.Left, num2, rectangle.Right, num2);
			return;
		}
		Point[] array = new Point[count];
		for (int i = 0; i < count; i++)
		{
			int num3 = (_head - (count - 1 - i) + 96) % 48;
			float num4 = Math.Max(0f, Math.Min(max, data[num3]));
			int num5 = rectangle.X + (int)((float)i / (float)(count - 1) * (float)(rectangle.Width - 1));
			int num6 = rectangle.Bottom - (int)(num4 / max * (float)(rectangle.Height - 1));
			ref Point reference = ref array[i];
			reference = new Point(num5, num6);
		}
		using (LinearGradientBrush brush = new LinearGradientBrush(new Rectangle(rectangle.X, rectangle.Y, rectangle.Width, Math.Max(1, rectangle.Height)), Color.FromArgb(70, color), Color.FromArgb(6, color), LinearGradientMode.Vertical))
		{
			Point[] array2 = new Point[array.Length + 2];
			Array.Copy(array, array2, array.Length);
			ref Point reference2 = ref array2[array.Length];
			reference2 = new Point(rectangle.Right - 1, rectangle.Bottom);
			ref Point reference3 = ref array2[array.Length + 1];
			reference3 = new Point(rectangle.X, rectangle.Bottom);
			g.FillPolygon(brush, array2);
		}
		using Pen pen2 = new Pen(color, Math.Max(1f, S(1)));
		g.DrawLines(pen2, array);
	}

	private void DrawMetric(Graphics g, int x, int y, string key, string val, Color valColor)
	{
		TextRenderer.DrawText(g, key, Theme.UiSmall, new Rectangle(x, y, S(34), S(17)), Color.FromArgb(110, 119, 133), TextFormatFlags.VerticalCenter);
		TextRenderer.DrawText(g, val, Theme.UiSmall, new Rectangle(x + S(40), y, Width - x - S(46), S(17)), valColor, TextFormatFlags.EndEllipsis | TextFormatFlags.VerticalCenter);
	}
}
internal sealed class FoundModel
{
	public string Name;

	public string Path;

	public string File;

	public long Bytes;

	public int Shards;

	public string SizeText => ((double)Bytes / 1073741824.0).ToString("0.0") + " GB";
}
internal static class ModelScanner
{
	public static List<FoundModel> Scan(string root, int maxDepth)
	{
		List<FoundModel> list = new List<FoundModel>();
		if (string.IsNullOrEmpty(root) || !Directory.Exists(root))
		{
			return list;
		}
		Dictionary<string, FoundModel> dictionary = new Dictionary<string, FoundModel>(StringComparer.OrdinalIgnoreCase);
		Stack<KeyValuePair<string, int>> stack = new Stack<KeyValuePair<string, int>>();
		stack.Push(new KeyValuePair<string, int>(root, 0));
		while (stack.Count > 0)
		{
			KeyValuePair<string, int> keyValuePair = stack.Pop();
			string key = keyValuePair.Key;
			int value = keyValuePair.Value;
			string[] array;
			try
			{
				array = Directory.GetFiles(key, "*.gguf", SearchOption.TopDirectoryOnly);
			}
			catch
			{
				array = new string[0];
			}
			string[] array2 = array;
			foreach (string text in array2)
			{
				if (!Path.GetFileName(text).StartsWith("mmproj", StringComparison.OrdinalIgnoreCase))
				{
					string text2 = GroupKey(text);
					if (!dictionary.TryGetValue(text2, out var value2))
					{
						value2 = new FoundModel();
						value2.Name = Path.GetFileNameWithoutExtension(text2);
						value2.Path = Path.GetDirectoryName(text);
						value2.File = text;
						value2.Bytes = 0L;
						value2.Shards = 0;
						dictionary[text2] = value2;
					}
					try
					{
						value2.Bytes += new FileInfo(text).Length;
					}
					catch
					{
					}
					value2.Shards++;
				}
			}
			if (value >= maxDepth)
			{
				continue;
			}
			string[] array3;
			try
			{
				array3 = Directory.GetDirectories(key);
			}
			catch
			{
				array3 = new string[0];
			}
			array2 = array3;
			foreach (string text3 in array2)
			{
				string fileName = Path.GetFileName(text3);
				if (!fileName.StartsWith("$", StringComparison.Ordinal) && !fileName.Equals("System Volume Information", StringComparison.OrdinalIgnoreCase))
				{
					stack.Push(new KeyValuePair<string, int>(text3, value + 1));
				}
			}
		}
		list.AddRange(dictionary.Values);
		list.Sort((FoundModel a, FoundModel b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
		return list;
	}

	private static string GroupKey(string file)
	{
		string fileName = Path.GetFileName(file);
		int num = fileName.LastIndexOf("-of-", StringComparison.OrdinalIgnoreCase);
		if (num > 1)
		{
			int num2 = fileName.LastIndexOf('-', num - 1);
			if (num2 > 1)
			{
				return Path.GetDirectoryName(file) + "\\" + fileName.Substring(0, num2);
			}
		}
		return file;
	}
}
internal sealed class ModelConfig
{
	public string Path;

	public int Port;

	public string Log;

	public string ModelName;

	public string DisplayName;

	public string ModelRef;
}
internal static class ModelSupport
{
	public static ModelConfig Find(FoundModel m)
	{
		try
		{
			string[] files = Directory.GetFiles(Strata.StrataDir, "strata-*.json");
			foreach (string path in files)
			{
				string text;
				try
				{
					text = File.ReadAllText(path);
				}
				catch
				{
					continue;
				}
				string plain = text.Replace("\\\\", "\\");
				string text2 = FirstGguf(plain);
				if (text2 != null)
				{
					string directoryName = Path.GetDirectoryName(text2);
					if (directoryName != null && string.Equals(directoryName.TrimEnd('\\'), m.Path.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase) && Path.GetFileName(text2).IndexOf(m.Name, StringComparison.OrdinalIgnoreCase) >= 0)
					{
						return new ModelConfig
						{
							Path = path,
							Port = (int)Num(text, "port"),
							Log = Str(plain, "log"),
							ModelName = Str(plain, "model_name"),
							DisplayName = Str(plain, "display_name"),
							ModelRef = text2
						};
					}
				}
			}
		}
		catch
		{
		}
		return null;
	}

	private static string FirstGguf(string plain)
	{
		Match match = Regex.Match(plain, "\"([A-Za-z]:\\\\[^\"]*?\\.gguf)\"");
		if (!match.Success)
		{
			return null;
		}
		return match.Groups[1].Value;
	}

	private static string Str(string plain, string key)
	{
		Match match = Regex.Match(plain, "\"" + key + "\"\\s*:\\s*\"([^\"]*)\"");
		if (!match.Success)
		{
			return "";
		}
		return match.Groups[1].Value;
	}

	private static double Num(string raw, string key)
	{
		Match match = Regex.Match(raw, "\"" + key + "\"\\s*:\\s*([0-9]+)");
		if (match.Success && double.TryParse(match.Groups[1].Value, out var result))
		{
			return result;
		}
		return 0.0;
	}
}
internal sealed class ScanDialog : Form
{
	private readonly ListBox _list;

	private readonly Label _head;

	public FoundModel Selected { get; private set; }

	public ScanDialog(string root, List<FoundModel> items)
	{
		Text = "模型扫描结果";
		ClientSize = new Size(Theme.Px(880), Theme.Px(540));
		MinimumSize = new Size(Theme.Px(520), Theme.Px(340));
		FormBorderStyle = FormBorderStyle.Sizable;
		MaximizeBox = true;
		MinimizeBox = true;
		StartPosition = FormStartPosition.CenterParent;
		BackColor = Theme.Bg;
		Font = Theme.Ui;
		DoubleBuffered = true;
		int value = 1;
		try
		{
			DwmSetWindowAttribute(Handle, 20, ref value, 4);
		}
		catch
		{
		}
		_head = new Label();
		_head.Text = "目录  " + root + "\n5 层内找到 " + items.Count + " 个疑似 Strata 模型（*.gguf，分片自动合并）";
		_head.Font = Theme.UiSmall;
		_head.ForeColor = Theme.Muted;
		_head.BackColor = Theme.Bg;
		_head.SetBounds(Theme.Px(20), Theme.Px(14), ClientSize.Width - Theme.Px(40), Theme.Px(40));
		_list = new ListBox();
		_list.BorderStyle = BorderStyle.None;
		_list.DrawMode = DrawMode.OwnerDrawFixed;
		_list.ItemHeight = Theme.Px(46);
		_list.BackColor = Theme.CardAlt;
		_list.IntegralHeight = false;
		_list.DrawItem += DrawItemHandler;
		foreach (FoundModel item in items)
		{
			_list.Items.Add(item);
		}
		FlatButton close = new FlatButton();
		close.Text = "关闭";
		close.Kind = ButtonKind.Ghost;
		close.Click += (object param0, EventArgs param1) =>
		{
			DialogResult = DialogResult.Cancel;
			Close();
		};
		FlatButton ok = new FlatButton();
		ok.Text = "确定添加";
		ok.Kind = ButtonKind.Primary;
		ok.Click += (object param0, EventArgs param1) =>
		{
			FoundModel foundModel = _list.SelectedItem as FoundModel;
			if (foundModel == null && _list.Items.Count > 0)
			{
				foundModel = (FoundModel)_list.Items[0];
			}
			if (foundModel != null)
			{
				Selected = foundModel;
				DialogResult = DialogResult.OK;
				Close();
			}
		};
		FlatButton open = new FlatButton();
		open.Text = "打开所在目录";
		open.Kind = ButtonKind.Ghost;
		open.Click += (object param0, EventArgs param1) =>
		{
			if (_list.SelectedItem is FoundModel foundModel)
			{
				try
				{
					Process.Start("explorer.exe", "\"" + foundModel.Path + "\"");
				}
				catch
				{
				}
			}
		};
		Controls.Add(_head);
		Controls.Add(_list);
		Controls.Add(open);
		Controls.Add(close);
		Controls.Add(ok);
		Resize += (object param0, EventArgs param1) =>
		{
			int num = ClientSize.Width;
			int num2 = ClientSize.Height;
			_head.SetBounds(Theme.Px(20), Theme.Px(14), num - Theme.Px(40), Theme.Px(40));
			_list.SetBounds(Theme.Px(20), Theme.Px(60), num - Theme.Px(40), num2 - Theme.Px(124));
			ok.SetBounds(num - Theme.Px(120), num2 - Theme.Px(52), Theme.Px(100), Theme.Px(34));
			close.SetBounds(num - Theme.Px(230), num2 - Theme.Px(52), Theme.Px(100), Theme.Px(34));
			open.SetBounds(num - Theme.Px(370), num2 - Theme.Px(52), Theme.Px(130), Theme.Px(34));
		};
		Resize += (object param0, EventArgs param1) =>
		{
		};
		OnResize(EventArgs.Empty);
	}

	[DllImport("dwmapi.dll")]
	private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

	private void DrawItemHandler(object sender, DrawItemEventArgs e)
	{
		if (e.Index >= 0)
		{
			FoundModel foundModel = (FoundModel)_list.Items[e.Index];
			bool flag = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
			using (SolidBrush brush = new SolidBrush(flag ? Color.FromArgb(46, 51, 61) : Theme.CardAlt))
			{
				e.Graphics.FillRectangle(brush, e.Bounds);
			}
			TextRenderer.DrawText(e.Graphics, foundModel.Name, flag ? Theme.UiBold : Theme.Ui, new Rectangle(e.Bounds.X + Theme.Px(12), e.Bounds.Y + Theme.Px(5), e.Bounds.Width - Theme.Px(150), Theme.Px(20)), Theme.Text, TextFormatFlags.EndEllipsis);
			TextRenderer.DrawText(e.Graphics, foundModel.Path, Theme.UiSmall, new Rectangle(e.Bounds.X + Theme.Px(12), e.Bounds.Y + Theme.Px(24), e.Bounds.Width - Theme.Px(150), Theme.Px(18)), Theme.Muted, TextFormatFlags.EndEllipsis);
			TextRenderer.DrawText(e.Graphics, foundModel.SizeText + ((foundModel.Shards > 1) ? ("  ·  " + foundModel.Shards + " 片") : ""), Theme.UiSmall, new Rectangle(e.Bounds.Right - Theme.Px(136), e.Bounds.Y + Theme.Px(5), Theme.Px(124), Theme.Px(20)), Theme.Accent, TextFormatFlags.Right);
		}
	}
}
internal sealed class NameDialog : Form
{
	private readonly TextBox _box;

	public string ModelName
	{
		get
		{
			return (_box.Text ?? "").Trim();
		}
	}

	public NameDialog(string title, string label, string initial)
	{
		Text = title;
		ClientSize = new Size(Theme.Px(460), Theme.Px(170));
		MinimumSize = new Size(Theme.Px(360), Theme.Px(200));
		FormBorderStyle = FormBorderStyle.Sizable;
		MaximizeBox = true;
		MinimizeBox = true;
		StartPosition = FormStartPosition.CenterParent;
		BackColor = Theme.Bg;
		Font = Theme.Ui;
		Label label2 = new Label();
		label2.Text = label;
		label2.ForeColor = Theme.Text;
		label2.BackColor = Theme.Bg;
		label2.AutoSize = false;
		label2.AutoEllipsis = true;
		label2.SetBounds(Theme.Px(20), Theme.Px(16), Theme.Px(420), Theme.Px(22));
		_box = new TextBox();
		_box.Text = initial ?? "";
		_box.BackColor = Theme.CardAlt;
		_box.ForeColor = Theme.Text;
		_box.BorderStyle = BorderStyle.FixedSingle;
		_box.SetBounds(Theme.Px(20), Theme.Px(44), Theme.Px(420), Theme.Px(26));
		FlatButton ok = new FlatButton();
		ok.Text = "确定";
		ok.Kind = ButtonKind.Primary;
		ok.Click += (object s, EventArgs e) =>
		{
			DialogResult = DialogResult.OK;
			Close();
		};
		FlatButton cancel = new FlatButton();
		cancel.Text = "取消";
		cancel.Kind = ButtonKind.Ghost;
		cancel.Click += (object s, EventArgs e) =>
		{
			DialogResult = DialogResult.Cancel;
			Close();
		};
		ok.SetBounds(Theme.Px(340), Theme.Px(120), Theme.Px(100), Theme.Px(34));
		cancel.SetBounds(Theme.Px(230), Theme.Px(120), Theme.Px(100), Theme.Px(34));
		Controls.Add(label2);
		Controls.Add(_box);
		Controls.Add(ok);
		Controls.Add(cancel);
		Action layout = delegate
		{
			int num = Math.Max(Theme.Px(200), ClientSize.Width - Theme.Px(40));
			label2.SetBounds(Theme.Px(20), Theme.Px(16), num, Theme.Px(22));
			_box.SetBounds(Theme.Px(20), Theme.Px(44), num, Theme.Px(26));
			int num2 = ClientSize.Height - Theme.Px(50);
			ok.SetBounds(ClientSize.Width - Theme.Px(120), num2, Theme.Px(100), Theme.Px(34));
			cancel.SetBounds(ClientSize.Width - Theme.Px(230), num2, Theme.Px(100), Theme.Px(34));
		};
		Resize += delegate
		{
			layout();
		};
		layout();
		Shown += (object s, EventArgs e) =>
		{
			_box.Focus();
			_box.SelectAll();
		};
		_box.KeyDown += (object s, KeyEventArgs e) =>
		{
			if (e.KeyCode == Keys.Enter)
			{
				e.Handled = true;
				DialogResult = DialogResult.OK;
				Close();
			}
			else if (e.KeyCode == Keys.Escape)
			{
				e.Handled = true;
				DialogResult = DialogResult.Cancel;
				Close();
			}
		};
	}
}
internal sealed class GgufInfo
{
	public string Path;

	public string Arch = "";

	public string Name = "";

	public long ContextTokens;

	public bool HasVision;

	public string MmprojPath = "";

	public bool HasPle;
}
internal static class ConfigGen
{
	public static GgufInfo ReadGguf(string gguf)
	{
		GgufInfo ggufInfo = new GgufInfo();
		ggufInfo.Path = gguf;
		try
		{
			using FileStream input = new FileStream(gguf, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
			using BinaryReader binaryReader = new BinaryReader(input);
			byte[] array = binaryReader.ReadBytes(4);
			if (array.Length < 4 || Encoding.ASCII.GetString(array) != "GGUF")
			{
				return ggufInfo;
			}
			binaryReader.ReadUInt32();
			long numTensors = binaryReader.ReadInt64();
			long num = binaryReader.ReadInt64();
			for (long num2 = 0L; num2 < num; num2++)
			{
				string text = ReadString(binaryReader);
				uint type = binaryReader.ReadUInt32();
				object obj = ReadValue(binaryReader, type, 0);
				if (text == "general.architecture" && obj is string)
				{
					ggufInfo.Arch = (string)obj;
				}
				else if (text == "general.name" && obj is string)
				{
					ggufInfo.Name = (string)obj;
				}
				else if (text.EndsWith(".context_length", StringComparison.Ordinal) && obj is long)
				{
					ggufInfo.ContextTokens = (long)obj;
				}
			}
			if (numTensors > 0 && numTensors < 1000000)
			{
				for (long ti = 0L; ti < numTensors; ti++)
				{
					string tensorName = ReadString(binaryReader);
					uint nd = binaryReader.ReadUInt32();
					for (uint di = 0u; di < nd; di++)
					{
						binaryReader.ReadUInt64();
					}
					binaryReader.ReadUInt32();
					binaryReader.ReadUInt64();
					if (tensorName == "per_layer_token_embd.weight")
					{
						ggufInfo.HasPle = true;
					}
				}
			}
		}
		catch
		{
		}
		try
		{
			string[] files = Directory.GetFiles(Path.GetDirectoryName(gguf), "mmproj*.gguf");
			int num3 = 0;
			if (num3 < files.Length)
			{
				string mmprojPath = files[num3];
				ggufInfo.HasVision = true;
				ggufInfo.MmprojPath = mmprojPath;
			}
		}
		catch
		{
		}
		return ggufInfo;
	}

	private static string ReadString(BinaryReader br)
	{
		ulong num = br.ReadUInt64();
		if (num > 16777216)
		{
			throw new IOException("string too long");
		}
		byte[] bytes = br.ReadBytes((int)num);
		return Encoding.UTF8.GetString(bytes);
	}

	private static object ReadValue(BinaryReader br, uint type, int depth)
	{
		switch (type)
		{
		case 0u:
			return (long)br.ReadByte();
		case 1u:
			return (long)br.ReadSByte();
		case 2u:
			return (long)br.ReadUInt16();
		case 3u:
			return (long)br.ReadInt16();
		case 4u:
			return (long)br.ReadUInt32();
		case 5u:
			return (long)br.ReadInt32();
		case 6u:
			return (double)br.ReadSingle();
		case 7u:
			return br.ReadByte() != 0;
		case 8u:
			return ReadString(br);
		case 9u:
		{
			uint type2 = br.ReadUInt32();
			ulong num = br.ReadUInt64();
			if (depth > 2 || num > 100000)
			{
				throw new IOException("array too large");
			}
			for (ulong num2 = 0uL; num2 < num; num2++)
			{
				ReadValue(br, type2, depth + 1);
			}
			return null;
		}
		case 10u:
			return (long)br.ReadUInt64();
		case 11u:
			return br.ReadInt64();
		case 12u:
			return br.ReadDouble();
		default:
			throw new IOException("bad type " + type);
		}
	}

	public static bool HasTensorName(string path, string want)
	{
		try
		{
			using FileStream input = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
			using BinaryReader binaryReader = new BinaryReader(input);
			if (Encoding.ASCII.GetString(binaryReader.ReadBytes(4)) != "GGUF")
			{
				return false;
			}
			binaryReader.ReadUInt32();
			long nt = binaryReader.ReadInt64();
			long nkv = binaryReader.ReadInt64();
			for (long i = 0L; i < nkv; i++)
			{
				ReadString(binaryReader);
				uint t = binaryReader.ReadUInt32();
				ReadValue(binaryReader, t, 0);
			}
			if (nt < 0 || nt > 1000000)
			{
				return false;
			}
			for (long i = 0L; i < nt; i++)
			{
				string name = ReadString(binaryReader);
				uint nd = binaryReader.ReadUInt32();
				for (uint d = 0u; d < nd; d++)
				{
					binaryReader.ReadUInt64();
				}
				binaryReader.ReadUInt32();
				binaryReader.ReadUInt64();
				if (name == want)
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

	private static string GroupPrefix(string path)
	{
		string name = Path.GetFileName(path);
		int n = name.LastIndexOf("-of-", StringComparison.OrdinalIgnoreCase);
		if (n > 1)
		{
			int k = name.LastIndexOf('-', n - 1);
			if (k > 1)
			{
				return name.Substring(0, k);
			}
		}
		return name;
	}

	public static string FindPleShard(string gguf)
	{
		try
		{
			string dir = Path.GetDirectoryName(gguf);
			string prefix = GroupPrefix(gguf);
			foreach (string f in Directory.GetFiles(dir, "*.gguf"))
			{
				if (string.Equals(f, gguf, StringComparison.OrdinalIgnoreCase))
				{
					continue;
				}
				if (Path.GetFileName(f).StartsWith("mmproj", StringComparison.OrdinalIgnoreCase))
				{
					continue;
				}
				if (!string.Equals(GroupPrefix(f), prefix, StringComparison.OrdinalIgnoreCase))
				{
					continue;
				}
				if (HasTensorName(f, "per_layer_token_embd.weight"))
				{
					return f;
				}
			}
		}
		catch
		{
		}
		return "";
	}

	public static string FindDataRoot(string gguf)
	{
		try
		{
			string cur = Path.GetDirectoryName(Path.GetFullPath(gguf));
			for (int i = 0; i < 6 && !string.IsNullOrEmpty(cur); i++)
			{
				if (string.Equals(Path.GetFileName(cur), "models", StringComparison.OrdinalIgnoreCase))
				{
					return Path.GetDirectoryName(cur);
				}
				cur = Path.GetDirectoryName(cur);
			}
		}
		catch
		{
		}
		try
		{
			string s = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Strata", "settings.json");
			if (File.Exists(s))
			{
				string text = File.ReadAllText(s, Encoding.UTF8);
				Match m = Regex.Match(text, "\"data_dir\"\\s*:\\s*\"((?:\\\\.|[^\"\\\\])*)\"");
				if (m.Success)
				{
					string v = Regex.Unescape(m.Groups[1].Value);
					if (v.Length > 0)
					{
						return v;
					}
				}
			}
		}
		catch
		{
		}
		return "";
	}

	public static string FindPack(string gguf)
	{
		try
		{
			string root = FindDataRoot(gguf);
			if (root.Length == 0)
			{
				return "";
			}
			string packs = Path.Combine(root, "packs");
			if (!Directory.Exists(packs))
			{
				return "";
			}
			string shardName = Path.GetFileName(gguf);
			string best = "";
			DateTime bestTime = DateTime.MinValue;
			foreach (string dir in Directory.GetDirectories(packs))
			{
				bool hit = false;
				foreach (string fn in new string[4] { "native_experts.txt", "compat-bf16.json", "conversions.json", "index.txt" })
				{
					string p = Path.Combine(dir, fn);
					if (!File.Exists(p))
					{
						continue;
					}
					try
					{
						if (File.ReadAllText(p, Encoding.UTF8).IndexOf(shardName, StringComparison.OrdinalIgnoreCase) >= 0)
						{
							hit = true;
							break;
						}
					}
					catch
					{
					}
				}
				if (hit)
				{
					DateTime t = Directory.GetLastWriteTime(dir);
					if (best.Length == 0 || t > bestTime)
					{
						best = dir;
						bestTime = t;
					}
				}
			}
			return best;
		}
		catch
		{
			return "";
		}
	}

	public static bool SetDisplayName(string configPath, string name)
	{
		try
		{
			if (string.IsNullOrEmpty(configPath) || !File.Exists(configPath))
			{
				return false;
			}
			string text = File.ReadAllText(configPath, Encoding.UTF8);
			string esc = J(name);
			Match m = Regex.Match(text, "\"display_name\"\\s*:\\s*\"(?:\\\\.|[^\"\\\\])*\"");
			if (m.Success)
			{
				text = text.Substring(0, m.Index) + "\"display_name\": " + esc + text.Substring(m.Index + m.Length);
			}
			else
			{
				Match m2 = Regex.Match(text, "\"model_name\"\\s*:\\s*\"(?:\\\\.|[^\"\\\\])*\"");
				if (m2.Success)
				{
					text = text.Substring(0, m2.Index) + m2.Value + ",\n \"display_name\": " + esc + text.Substring(m2.Index + m2.Length);
				}
				else
				{
					Match m3 = Regex.Match(text, "\\{");
					if (!m3.Success)
					{
						return false;
					}
					text = text.Insert(m3.Index + 1, "\n \"display_name\": " + esc + ",");
				}
			}
			File.Copy(configPath, configPath + ".bak-" + DateTime.Now.ToString("yyyyMMdd-HHmmss"), overwrite: true);
			File.WriteAllText(configPath, text, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
			return true;
		}
		catch
		{
			return false;
		}
	}

	public static string Slug(string name)
	{
		string text = (name ?? "").ToLowerInvariant();
		StringBuilder stringBuilder = new StringBuilder();
		string text2 = text;
		foreach (char c in text2)
		{
			if (char.IsLetterOrDigit(c))
			{
				stringBuilder.Append(c);
			}
			else if (c == '-' || c == '_' || c == '.')
			{
				stringBuilder.Append('-');
			}
		}
		string text3 = stringBuilder.ToString().Trim('-');
		while (text3.Contains("--"))
		{
			text3 = text3.Replace("--", "-");
		}
		if (text3.Length == 0)
		{
			text3 = "model";
		}
		if (text3.Length > 48)
		{
			text3 = text3.Substring(0, 48);
		}
		return text3;
	}

	public static string PickTemplate(string arch)
	{
		string result = null;
		int num = -1;
		string[] files = Directory.GetFiles(Strata.StrataDir, "strata-*.json");
		foreach (string text in files)
		{
			string text2;
			try
			{
				text2 = File.ReadAllText(text);
			}
			catch
			{
				continue;
			}
			string text3 = Str(text2, "arch");
			int num2 = 0;
			if (text3.Length > 0 && arch.Length > 0)
			{
				if (string.Equals(text3, arch, StringComparison.OrdinalIgnoreCase))
				{
					num2 = 100;
				}
				else if (text3.StartsWith(arch, StringComparison.OrdinalIgnoreCase) || arch.StartsWith(text3, StringComparison.OrdinalIgnoreCase))
				{
					num2 = 60;
				}
				else if (text3.Length > 4 && arch.Length > 4 && text3.Substring(0, 4) == arch.Substring(0, 4))
				{
					num2 = 40;
				}
			}
			if (text2.IndexOf("\"--pack\"", StringComparison.Ordinal) < 0)
			{
				num2 += 10;
			}
			if (num2 > num)
			{
				num = num2;
				result = text;
			}
		}
		return result;
	}

	public static string Str(string text, string key)
	{
		Match match = Regex.Match(text, "\"" + key + "\"\\s*:\\s*\"([^\"]*)\"");
		if (!match.Success)
		{
			return "";
		}
		return match.Groups[1].Value.Replace("\\\\", "\\");
	}

	public static int Int(string text, string key)
	{
		Match match = Regex.Match(text, "\"" + key + "\"\\s*:\\s*([0-9]+)");
		if (!match.Success || !int.TryParse(match.Groups[1].Value, out var result))
		{
			return 0;
		}
		return result;
	}

	public static int FreePort(int start)
	{
		for (int i = start; i < start + 40; i++)
		{
			bool flag = false;
			foreach (ModelInfo item in Strata.All)
			{
				if (item.Port == i)
				{
					flag = true;
				}
			}
			if (!flag)
			{
				try
				{
					TcpListener tcpListener = new TcpListener(IPAddress.Loopback, i);
					tcpListener.Start();
					tcpListener.Stop();
					return i;
				}
				catch
				{
				}
			}
		}
		return start;
	}

	public static string Generate(string templatePath, GgufInfo g, string displayName, int port, out string notes)
	{
		string text = File.ReadAllText(templatePath);
		StringBuilder stringBuilder = new StringBuilder();
		notes = "";
		if (string.IsNullOrEmpty(displayName))
		{
			displayName = ((g.Name.Length > 0) ? g.Name : Path.GetFileNameWithoutExtension(g.Path));
		}
		displayName = displayName.Trim();
		string text2 = Slug(displayName);
		string s = Path.Combine(Strata.StrataDir, "strata-" + text2 + ".log");
		string text3 = ((g.Arch.Length > 0) ? g.Arch : Str(text, "arch"));
		if (g.Arch.Length > 0 && !string.Equals(g.Arch, Str(text, "arch"), StringComparison.OrdinalIgnoreCase))
		{
			string text4 = notes;
			notes = text4 + "arch 用 gguf 里的 " + g.Arch + "（模板是 " + Str(text, "arch") + "）；";
		}
		long num = g.ContextTokens;
		if (num <= 0)
		{
			num = 131072L;
		}
		int num2 = TemplateContext(text);
		if (num2 > 0 && num > num2)
		{
			num = num2;
		}
		if (num > 262144)
		{
			num = 262144L;
		}
		bool qwen4 = text3.StartsWith("qwen4", StringComparison.OrdinalIgnoreCase);
		string s2 = Str(text, "exe");
		if (qwen4)
		{
			string qwen4Engine = Path.Combine(Strata.StrataDir, "engine-qwen4-v173\\strata.exe");
			if (File.Exists(qwen4Engine))
			{
				s2 = qwen4Engine;
			}
		}
		List<string> list = new List<string>();
		string pack = "";
		if (qwen4)
		{
			pack = FindPack(g.Path);
			string ple = FindPleShard(g.Path);
			if (pack.Length == 0)
			{
				notes += "没有找到引用这个 GGUF 的 pack（" + FindDataRoot(g.Path) + "\\packs），配置里没有 --pack，生成后请补上；";
			}
			if (ple.Length == 0)
			{
				notes += "没有在同目录找到装 per_layer_token_embd.weight 的分片，配置里没有 --ple-gguf；";
			}
			list.Add("--pack");
			list.Add(pack);
			list.Add("--native");
			list.Add(g.Path);
			if (ple.Length > 0)
			{
				list.Add("--ple-gguf");
				list.Add(ple);
				list.Add("--ple-io");
				list.Add("direct");
			}
			list.Add("--max-context");
			list.Add(num.ToString(CultureInfo.InvariantCulture));
			list.Add("--kv");
			list.Add("q4_0");
			if (num > 32768)
			{
				list.Add("--kv-resident");
				list.Add("32768");
			}
			list.Add("--conversation-cache-mib");
			list.Add("8192");
			list.Add("--conversation-spill-mib");
			list.Add("0");
			list.Add("--prefill");
			list.Add("auto");
			string profile = Path.Combine(Strata.StrataDir, "data\\expert-profile-qwen4.bin");
			list.Add("--expert-profile");
			list.Add(profile);
			list.Add("--expert-profile-save");
			list.Add(profile);
			list.Add("--expert-cache");
			list.Add("auto");
			list.Add("--spec");
			list.Add("4");
			list.Add("--spec-min-p");
			list.Add("0.5");
			if (g.HasVision)
			{
				list.Add("--vision");
			}
		}
		else
		{
			list.Add("--native");
			list.Add(g.Path);
			list.Add("--max-context");
			list.Add(num.ToString(CultureInfo.InvariantCulture));
			list.Add("--prefill");
			list.Add("auto");
			list.Add("--mtp");
			list.Add("0");
			if (g.HasVision)
			{
				list.Add("--vision");
			}
		}
		stringBuilder.Append("{\n");
		stringBuilder.Append(" \"exe\": ").Append(J(s2)).Append(",\n");
		stringBuilder.Append(" \"args\": [\n");
		for (int i = 0; i < list.Count; i++)
		{
			stringBuilder.Append("  ").Append(J(list[i]));
			stringBuilder.Append((i == list.Count - 1) ? "\n" : ",\n");
		}
		stringBuilder.Append(" ],\n");
		string text5 = Str(text, "cwd");
		if (text5.Length == 0)
		{
			text5 = Strata.StrataDir;
		}
		string text6 = Str(text, "api_key");
		if (text6.Length == 0)
		{
			text6 = "strata-local-2026";
		}
		string text7 = Str(text, "reasoning_effort");
		if (text7.Length == 0)
		{
			text7 = "medium";
		}
		string text8 = Str(text, "undeclared_tool_calls");
		if (text8.Length == 0)
		{
			text8 = "call";
		}
		int num3 = Int(text, "cuda");
		if (num3 <= 0)
		{
			num3 = 12;
		}
		int num4 = Int(text, "reasoning_budget_tokens");
		if (num4 <= 0)
		{
			num4 = 14336;
		}
		stringBuilder.Append(" \"cwd\": ").Append(J(text5)).Append(",\n");
		stringBuilder.Append(" \"model_name\": ").Append(J(text2)).Append(",\n");
		stringBuilder.Append(" \"display_name\": ").Append(J(displayName)).Append(",\n");
		stringBuilder.Append(" \"aliases\": [").Append(J(displayName)).Append("],\n");
		stringBuilder.Append(" \"arch\": ").Append(J(text3)).Append(",\n");
		stringBuilder.Append(" \"log\": ").Append(J(s)).Append(",\n");
		stringBuilder.Append(" \"port\": ").Append(port).Append(",\n");
		stringBuilder.Append(" \"cuda\": ").Append(num3).Append(",\n");
		stringBuilder.Append(" \"gpu\": [0],\n");
		stringBuilder.Append(" \"gpus_asked\": true,\n");
		stringBuilder.Append(" \"api_key\": ").Append(J(text6)).Append(",\n");
		stringBuilder.Append(" \"reasoning_effort\": ").Append(J(text7)).Append(",\n");
		stringBuilder.Append(" \"undeclared_tool_calls\": ").Append(J(text8)).Append(",\n");
		stringBuilder.Append(" \"reasoning_budget_tokens\": ").Append(num4).Append(",\n");
		string value = Regex.Match(text, "\"lib_dirs\"\\s*:\\s*\\[(.*?)\\]", RegexOptions.Singleline).Groups[1].Value;
		value = value.Replace("\r", "").Replace("\n", " ").Replace("  ", " ")
			.Trim();
		stringBuilder.Append(" \"lib_dirs\": [").Append(value).Append("]");
		string text9 = Str(text, "tokenizer");
		if (qwen4 && pack.Length > 0)
		{
			string packTok = Path.Combine(pack, "tokenizer");
			if (Directory.Exists(packTok))
			{
				text9 = packTok;
				notes += "tokenizer 用 pack 里的；";
			}
		}
		if (text9.Length > 0 && Directory.Exists(text9) && (qwen4 || string.Equals(Str(text, "arch"), g.Arch, StringComparison.OrdinalIgnoreCase)))
		{
			stringBuilder.Append(",\n \"tokenizer\": ").Append(J(text9));
			if (!qwen4)
			{
				notes += "tokenizer 沿用模板（同 arch）；";
			}
		}
		if (g.HasVision)
		{
			string s3 = Path.Combine(Strata.StrataDir, "engine-cuda12\\strata-vision.exe");
			if (qwen4)
			{
				string qwen4Vision = Path.Combine(Strata.StrataDir, "engine-qwen4-v173\\strata-vision.exe");
				if (File.Exists(qwen4Vision))
				{
					s3 = qwen4Vision;
				}
			}
			stringBuilder.Append(",\n \"vision\": {\n");
			stringBuilder.Append("  \"exe\": ").Append(J(s3)).Append(",\n");
			stringBuilder.Append("  \"mmproj\": ").Append(J(g.MmprojPath)).Append(",\n");
			stringBuilder.Append("  \"model\": ").Append(J(g.Path)).Append(",\n");
			stringBuilder.Append("  \"gpu\": false,\n");
			stringBuilder.Append("  \"max_tokens\": 300,\n");
			stringBuilder.Append("  \"threads\": 8\n");
			stringBuilder.Append(" }");
		}
		stringBuilder.Append("\n}\n");
		return stringBuilder.ToString();
	}

	private static int TemplateContext(string text)
	{
		Match match = Regex.Match(text, "\"--max-context\"\\s*,\\s*\"?([0-9]+)\"?");
		if (!match.Success || !int.TryParse(match.Groups[1].Value, out var result))
		{
			return 0;
		}
		return result;
	}

	private static string J(string s)
	{
		return "\"" + (s ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
	}
}
internal sealed class MonitorSettingsDialog : Form
{
	private readonly RadioButton _auto;

	private readonly RadioButton _manual;

	private readonly TextBox _url;

	public string BaseUrl { get; private set; }

	private static string PortListText()
	{
		List<int> list = EnvScan.Ports();
		if (list.Count == 0)
		{
			return "未检测到";
		}
		return string.Join(" / ", list.ConvertAll((int p) => p.ToString()).ToArray());
	}

	public MonitorSettingsDialog(string current)
	{
		Func<int, int> func = Theme.Px;
		Text = "监控接口";
		ClientSize = new Size(func(520), func(250));
		MinimumSize = new Size(func(420), func(240));
		FormBorderStyle = FormBorderStyle.Sizable;
		MaximizeBox = true;
		MinimizeBox = true;
		StartPosition = FormStartPosition.CenterParent;
		BackColor = Theme.Bg;
		Font = Theme.Ui;
		DoubleBuffered = true;
		int value = 1;
		try
		{
			DwmSetWindowAttribute(Handle, 20, ref value, 4);
		}
		catch
		{
		}
		bool flag = !string.IsNullOrEmpty(current);
		BaseUrl = current ?? "";
		_auto = new RadioButton();
		_auto.Text = "自适应（自动选择在线端口：" + PortListText() + "）";
		_auto.ForeColor = Theme.Text;
		_auto.BackColor = Theme.Bg;
		_auto.AutoSize = false;
		_auto.AutoEllipsis = true;
		_auto.Checked = !flag;
		_manual = new RadioButton();
		_manual.Text = "指定接口地址";
		_manual.ForeColor = Theme.Text;
		_manual.BackColor = Theme.Bg;
		_manual.AutoSize = false;
		_manual.AutoEllipsis = true;
		_manual.Checked = flag;
		_url = new TextBox();
		_url.Text = (flag ? current : "http://127.0.0.1:8086");
		_url.BackColor = Theme.CardAlt;
		_url.ForeColor = Theme.Text;
		_url.BorderStyle = BorderStyle.FixedSingle;
		_url.Enabled = flag;
		FlatButton flatButton = new FlatButton();
		flatButton.Text = "保存";
		flatButton.Kind = ButtonKind.Primary;
		flatButton.Click += (object param0, EventArgs param1) =>
		{
			if (_manual.Checked)
			{
				string text = (_url.Text ?? "").Trim();
				if (!text.StartsWith("http", StringComparison.OrdinalIgnoreCase))
				{
					MessageBox.Show(this, "地址要以 http:// 开头，例如 http://127.0.0.1:8086", "监控接口");
					return;
				}
				BaseUrl = text.TrimEnd('/');
			}
			else
			{
				BaseUrl = "";
			}
			DialogResult = DialogResult.OK;
			Close();
		};
		FlatButton flatButton2 = new FlatButton();
		flatButton2.Text = "取消";
		flatButton2.Kind = ButtonKind.Ghost;
		flatButton2.Click += (object param0, EventArgs param1) =>
		{
			DialogResult = DialogResult.Cancel;
			Close();
		};
		_auto.CheckedChanged += (object param0, EventArgs param1) =>
		{
			_url.Enabled = _manual.Checked;
		};
		_manual.CheckedChanged += (object param0, EventArgs param1) =>
		{
			_url.Enabled = _manual.Checked;
		};
		Controls.Add(_auto);
		Controls.Add(_manual);
		Controls.Add(_url);
		Controls.Add(flatButton);
		Controls.Add(flatButton2);
		_auto.SetBounds(func(24), func(24), func(460), func(26));
		_manual.SetBounds(func(24), func(62), func(200), func(26));
		_url.SetBounds(func(44), func(96), func(440), func(26));
		flatButton2.SetBounds(func(280), func(196), func(100), func(34));
		flatButton.SetBounds(func(390), func(196), func(100), func(34));
		Action layout = delegate
		{
			int num = ClientSize.Width;
			int num2 = ClientSize.Height;
			_auto.SetBounds(func(24), func(24), Math.Max(func(100), num - func(48)), func(26));
			_manual.SetBounds(func(24), func(62), Math.Max(func(100), num - func(48)), func(26));
			_url.SetBounds(func(44), func(96), Math.Max(func(80), num - func(88)), func(26));
			int y = num2 - func(54);
			flatButton.SetBounds(num - func(130), y, func(100), func(34));
			flatButton2.SetBounds(num - func(240), y, func(100), func(34));
		};
		Resize += delegate
		{
			layout();
		};
		layout();
	}

	[DllImport("dwmapi.dll")]
	private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);
}
internal sealed class MainForm : Form
{
	private Card _modeCard;

	private Card _modelCard;

	private Card _hintCard;

	private Card _envCard;

	private Card _consoleCard;

	private Card _logCard;

	private Card _monCard;

	private FlatButton _btnStart;

	private FlatButton _btnStop;

	private FlatButton _btnExit;

	private FlatButton _btnRefresh;

	private FlatButton _btnPick;

	private FlatButton _btnRename;

	private FlatButton _btnApi;

	private FlatButton _btnDel;

	private FlatButton _btnRestore;

	private Label _lblEmpty;

	private SplitterBar _sp1;

	private SplitterBar _sp2;

	private SplitterBar _spCol;

	private SplitterBar _spConsole;

	private SplitterBar _spLogMon;

	private int _hMode = -1;

	private int _hModel = -1;

	private int _wLeft = -1;

	private int _hConsole = -1;

	private float _logRatio = 0.52f;

	private string _modelRoot;

	private ListBox _models;

	private RichTextBox _console;

	private RichTextBox _log;

	private StatusPill _pill;

	private Label _lblHint;

	private ToolTip _tip;

	private Label _lblModel;

	private Label _lblGpu;

	private Label _lblMem;

	private Label _lblPorts;

	private Label _lblRoot;

	private Label _lblEngine;

	private Label _lblPath;

	private MonitorPanel _mon;

	private readonly PayloadRunner _runnerStart = new PayloadRunner();

	private readonly PayloadRunner _runnerStop = new PayloadRunner();

	private readonly EngineTail _tail = new EngineTail();

	private readonly LiveLog _live = new LiveLog();

	private int _livePort = -1;

	private string _liveLog = "";

	private DateTime _liveChecked = DateTime.MinValue;

	private DateTime _liveFindTick = DateTime.MinValue;

	private DateTime _liveScan = DateTime.MinValue;

	private DateTime _speedAt = DateTime.MinValue;

	private bool _autoSelected;

	private readonly Monitor _monitor = new Monitor();

	private bool _startBusy;

	private bool _stopBusy;

	private Snapshot _snap = new Snapshot();

	private Bitmap _appIcon;

	private ModelInfo _pendingStart;

	private static string LayoutFile => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "StrataModel", "layout.txt");

	private static string SettingsFile => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "StrataModel", "root.txt");

	private static string MonitorFile => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "StrataModel", "monitor.txt");

	private static string ModelsFile => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "StrataModel", "models.txt");

	private static string HiddenFile => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "StrataModel", "hidden.txt");

	private static int P(int v)
	{
		return Theme.Px(v);
	}

	[DllImport("user32.dll")]
	private static extern uint GetDpiForWindow(IntPtr hwnd);

	[DllImport("dwmapi.dll")]
	private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

	public MainForm()
	{
		AutoScaleMode = AutoScaleMode.None;
		Text = "Strata 本地模型";
		BackColor = Theme.Bg;
		ClientSize = new Size(P(1200), P(860));
		MinimumSize = new Size(P(900), P(720));
		StartPosition = FormStartPosition.CenterScreen;
		Font = Theme.Ui;
		DoubleBuffered = true;
		try
		{
			Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
		}
		catch
		{
		}
		try
		{
			_appIcon = Icon.ToBitmap();
		}
		catch
		{
		}
		Strata.RefreshModels();
		_modelRoot = LoadModelRoot();
		_monitor.ApiBase = LoadMonitorBase();
		BuildUi();
		LoadHidden();
		LoadAddedModels();
		LayoutAll();
		_monitor.Start(OnSnapshot);
		AppendConsole("Strata 控制台就绪：这里实时显示正在运行的引擎输出（模型由本界面、快捷方式还是别的入口启动/重启都一样跟着显示）。", Theme.ConsoleDim);
		AppendLog("界面已启动，等待操作。");
		DiagnoseOnStart();
		if (!File.Exists(Strata.StartExe))
		{
			AppendConsole("[错误] 找不到 " + Strata.StartExe, Theme.Err);
		}
	}

	private void BuildUi()
	{
		_tip = new ToolTip();
		_pill = new StatusPill();
		_modeCard = new Card();
		_modeCard.Title = "模式选择";
		_btnStart = new FlatButton();
		_btnStart.Text = "启 动";
		_btnStart.Kind = ButtonKind.Primary;
		_btnStart.Click += (object param0, EventArgs param1) =>
		{
			DoStart();
		};
		_btnStop = new FlatButton();
		_btnStop.Text = "停 止";
		_btnStop.Kind = ButtonKind.Danger;
		_btnStop.Click += (object param0, EventArgs param1) =>
		{
			DoStop();
		};
		_btnExit = new FlatButton();
		_btnExit.Text = "退出";
		_btnExit.Kind = ButtonKind.Ghost;
		_btnExit.Click += (object param0, EventArgs param1) =>
		{
			Close();
		};
		_modeCard.Controls.Add(_btnStart);
		_modeCard.Controls.Add(_btnStop);
		_modeCard.Controls.Add(_btnExit);
		_modelCard = new Card();
		_modelCard.Title = "模型选择";
		_btnRefresh = new FlatButton();
		_btnRefresh.Text = "刷新";
		_btnRefresh.Kind = ButtonKind.Ghost;
		_btnRefresh.Corner = 7;
		_btnRefresh.Click += (object param0, EventArgs param1) =>
		{
			RefreshSnapshot();
			AppendLog("已刷新模型状态。");
		};
		_btnPick = new FlatButton();
		_btnPick.Text = "选择地址";
		_btnPick.Kind = ButtonKind.Ghost;
		_btnPick.Corner = 7;
		_btnPick.Click += (object param0, EventArgs param1) =>
		{
			OnPickFolder();
		};
		_btnRename = new FlatButton();
		_btnRename.Text = "重命名";
		_btnRename.Kind = ButtonKind.Ghost;
		_btnRename.Corner = 7;
		_btnRename.Click += (object param0, EventArgs param1) =>
		{
			OnRenameModel();
		};
		_btnDel = new FlatButton();
		_btnDel.Text = "删除";
		_btnDel.Kind = ButtonKind.Ghost;
		_btnDel.Corner = 7;
		_btnDel.Enabled = false;
		_btnDel.Click += (object param0, EventArgs param1) =>
		{
			OnDeleteModel();
		};
		_models = new ListBox();
		_models.BorderStyle = BorderStyle.None;
		_models.DrawMode = DrawMode.OwnerDrawFixed;
		_models.ItemHeight = P(66);
		_models.BackColor = Theme.Card;
		_models.ForeColor = Theme.Text;
		_models.IntegralHeight = false;
		foreach (ModelInfo item in Strata.All)
		{
			_models.Items.Add(item);
		}
		_models.SelectedIndex = 0;
		_models.DrawItem += DrawModelItem;
		_models.DoubleClick += (object param0, EventArgs param1) =>
		{
			DoStart();
		};
		_models.SelectedIndexChanged += (object param0, EventArgs param1) =>
		{
			UpdateDeleteState();
		};
		_modelCard.Controls.Add(_btnRefresh);
		_modelCard.Controls.Add(_btnPick);
		_modelCard.Controls.Add(_btnRename);
		_modelCard.Controls.Add(_btnDel);
		_lblEmpty = new Label();
		_lblEmpty.Text = "模型列表是空的\n（内置模型被移除过，或全部删掉了）";
		_lblEmpty.TextAlign = ContentAlignment.MiddleCenter;
		_lblEmpty.Font = Theme.UiSmall;
		_lblEmpty.ForeColor = Theme.Muted;
		_lblEmpty.BackColor = Theme.Card;
		_lblEmpty.Visible = false;
		_btnRestore = new FlatButton();
		_btnRestore.Text = "恢复内置模型";
		_btnRestore.Kind = ButtonKind.Primary;
		_btnRestore.Visible = false;
		_btnRestore.Click += (object param0, EventArgs param1) =>
		{
			RestoreBuiltins();
		};
		_modelCard.Controls.Add(_lblEmpty);
		_modelCard.Controls.Add(_btnRestore);
		_modelCard.Controls.Add(_models);
		_hintCard = new Card();
		_hintCard.Title = "提示";
		_lblHint = MakeLabel(Theme.UiSmall, Theme.Muted);
		_lblHint.Text = "· 同一时间只能运行一个模型\n· 点「停止」释放显存与内存\n· 加载约 1–6 分钟，卡顿属正常\n· 双击模型卡片也可直接启动\n· 关闭界面不会停止模型，请用「停止」";
		_hintCard.Controls.Add(_lblHint);
		_envCard = new Card();
		_envCard.Title = "运行环境";
		_lblPath = MakeLabel(Theme.UiSmall, Theme.Muted);
		_lblRoot = MakeLabel(Theme.UiSmall, Theme.Muted);
		_lblPorts = MakeLabel(Theme.UiSmall, Theme.Muted);
		_lblEngine = MakeLabel(Theme.UiSmall, Theme.Muted);
		UpdateEnvLabels();
		_envCard.Controls.Add(_lblPath);
		_envCard.Controls.Add(_lblRoot);
		_envCard.Controls.Add(_lblPorts);
		_envCard.Controls.Add(_lblEngine);
		_consoleCard = new Card();
		_consoleCard.Title = "控制台";
		_console = new RichTextBox();
		_console.BorderStyle = BorderStyle.None;
		_console.BackColor = Theme.ConsoleBg;
		_console.ForeColor = Theme.ConsoleText;
		_console.Font = Theme.Mono;
		_console.ReadOnly = true;
		_console.WordWrap = true;
		_console.DetectUrls = false;
		_console.ScrollBars = RichTextBoxScrollBars.Vertical;
		_consoleCard.Controls.Add(_console);
		_logCard = new Card();
		_logCard.Title = "日志";
		_log = new RichTextBox();
		_log.BorderStyle = BorderStyle.None;
		_log.BackColor = Theme.ConsoleBg;
		_log.ForeColor = Theme.ConsoleDim;
		_log.Font = new Font(Theme.Mono.FontFamily, 8.5f);
		_log.ReadOnly = true;
		_log.DetectUrls = false;
		_log.ScrollBars = RichTextBoxScrollBars.Vertical;
		_logCard.Controls.Add(_log);
		_monCard = new Card();
		_monCard.Title = "监控";
		_mon = new MonitorPanel();
		_btnApi = new FlatButton();
		_btnApi.Text = "接口";
		_btnApi.Kind = ButtonKind.Ghost;
		_btnApi.Corner = 7;
		_btnApi.Click += (object param0, EventArgs param1) =>
		{
			OnMonitorSettings();
		};
		_monCard.Controls.Add(_btnApi);
		_monCard.Controls.Add(_mon);
		Controls.Add(_pill);
		Controls.Add(_modeCard);
		Controls.Add(_modelCard);
		Controls.Add(_hintCard);
		Controls.Add(_envCard);
		Controls.Add(_consoleCard);
		Controls.Add(_logCard);
		Controls.Add(_monCard);
		_sp1 = new SplitterBar();
		_sp1.Drag = (int dy) =>
		{
			DragModeHeight(dy);
		};
		_sp1.Dropped = () =>
		{
			SaveLayout();
		};
		_sp2 = new SplitterBar();
		_sp2.Drag = (int dy) =>
		{
			DragModelHeight(dy);
		};
		_sp2.Dropped = () =>
		{
			SaveLayout();
		};
		_spCol = new SplitterBar();
		_spCol.SetVertical(true);
		_spCol.Drag = (int dx) =>
		{
			DragLeftWidth(dx);
		};
		_spCol.Dropped = () =>
		{
			SaveLayout();
		};
		_spConsole = new SplitterBar();
		_spConsole.Drag = (int dy) =>
		{
			DragConsoleHeight(dy);
		};
		_spConsole.Dropped = () =>
		{
			SaveLayout();
		};
		_spLogMon = new SplitterBar();
		_spLogMon.SetVertical(true);
		_spLogMon.Drag = (int dx) =>
		{
			DragLogWidth(dx);
		};
		_spLogMon.Dropped = () =>
		{
			SaveLayout();
		};
		Controls.Add(_sp1);
		Controls.Add(_sp2);
		Controls.Add(_spCol);
		Controls.Add(_spConsole);
		Controls.Add(_spLogMon);
	}

	private static Label MakeLabel(Font f, Color c)
	{
		return new Label
		{
			Font = f,
			ForeColor = c,
			BackColor = Theme.Card,
			AutoSize = false,
			TextAlign = ContentAlignment.TopLeft,
			AutoEllipsis = true
		};
	}

	protected override void OnHandleCreated(EventArgs e)
	{
		base.OnHandleCreated(e);
		int value = 1;
		try
		{
			if (DwmSetWindowAttribute(Handle, 20, ref value, 4) != 0)
			{
				DwmSetWindowAttribute(Handle, 19, ref value, 4);
			}
		}
		catch
		{
		}
		float num = 96f;
		try
		{
			num = GetDpiForWindow(Handle);
		}
		catch
		{
		}
		if (num < 96f)
		{
			num = 96f;
		}
		Theme.Scale = num / 96f;
		ClientSize = new Size(P(1200), P(860));
		MinimumSize = new Size(P(900), P(720));
		if (_models != null)
		{
			_models.ItemHeight = P(66);
		}
		LoadLayout();
		LayoutAll();
		Invalidate();
	}

	protected override void OnShown(EventArgs e)
	{
		base.OnShown(e);
		try
		{
			string[] commandLineArgs = Environment.GetCommandLineArgs();
			foreach (string text in commandLineArgs)
			{
				if (text.StartsWith("--scan=", StringComparison.Ordinal))
				{
					string root = text.Substring(7).Trim('"');
					ScanAndShow(root);
					break;
				}
				if (text == "--settings")
				{
					OnMonitorSettings();
					break;
				}
				if (text.StartsWith("--add=", StringComparison.Ordinal))
				{
					string file = text.Substring(6).Trim('"');
					AddByPath(file);
					break;
				}
			}
		}
		catch
		{
		}
	}

	protected override void OnResize(EventArgs e)
	{
		base.OnResize(e);
		LayoutAll();
	}

	private void LayoutAll()
	{
		if (_models == null)
		{
			return;
		}
		int num = P(22);
		int num3 = ClientSize.Width;
		int num4 = ClientSize.Height;
		int num5 = P(88);
		int num6 = num4 - num5 - num;
		int num7 = num;
		// 左栏宽度：可拖动调节，同时保证右栏至少 P(420) 宽
		int minLeft = P(360);
		int maxLeft = Math.Min(P(640), Math.Max(minLeft, num3 - num7 - P(16) - num - P(420)));
		int num2 = ((_wLeft > 0) ? _wLeft : minLeft);
		if (num2 < minLeft)
		{
			num2 = minLeft;
		}
		if (num2 > maxLeft)
		{
			num2 = maxLeft;
		}
		_wLeft = num2;
		int num8 = num7 + num2 + P(16);
		int num9 = num3 - num8 - num;
		_pill.SetBounds(num3 - num - P(140), P(30), P(140), P(30));
		int num10 = num5;
		int num11 = ((_hMode > 0) ? _hMode : P(152));
		if (num11 < P(140))
		{
			num11 = P(140);
		}
		int num12 = num6 - P(126) - P(14) - P(120) - P(14) - P(60) - P(14);
		if (num11 > num12)
		{
			num11 = Math.Max(P(140), num12);
		}
		_modeCard.SetBounds(num7, num10, num2, num11);
		int numGap = P(8);
		int numBtnW = (num2 - P(32) - numGap) / 2;
		if (numBtnW < P(90))
		{
			numBtnW = P(90);
		}
		_btnStart.SetBounds(P(16), P(46), numBtnW, P(42));
		_btnStop.SetBounds(P(16) + numBtnW + numGap, P(46), numBtnW, P(42));
		_btnExit.SetBounds(P(16), P(100), num2 - P(32), P(34));
		if (_spCol != null)
		{
			_spCol.SetBounds(num7 + num2 + P(3), num5, P(10), num6);
		}
		num10 += num11;
		if (_sp1 != null)
		{
			_sp1.SetBounds(num7, num10 + P(3), num2, P(8));
		}
		num10 += P(14);
		int num13 = num5 + num6 - P(126);
		int num14 = num13 - P(14) - num10 - P(14) - P(60);
		int num15;
		if (_hModel > 0)
		{
			num15 = _hModel;
		}
		else
		{
			int count = _models.Items.Count;
			num15 = ((count == 0) ? P(190) : (count * P(66) + P(58)));
		}
		if (num15 > num14)
		{
			num15 = num14;
		}
		if (num15 < P(120))
		{
			num15 = P(120);
		}
		_modelCard.SetBounds(num7, num10, num2, num15);
		int num16 = num2 - P(12);
		int numBtnGap = P(4);
		int numDelW = P(44);
		int numRefreshW = P(44);
		int numRenameW = P(52);
		int numPickW = P(92);
		_btnDel.SetBounds(num16 - numDelW, P(13), numDelW, P(26));
		num16 -= numDelW + numBtnGap;
		_btnRefresh.SetBounds(num16 - numRefreshW, P(13), numRefreshW, P(26));
		num16 -= numRefreshW + numBtnGap;
		_btnRename.SetBounds(num16 - numRenameW, P(13), numRenameW, P(26));
		num16 -= numRenameW + numBtnGap;
		_btnPick.SetBounds(num16 - numPickW, P(13), numPickW, P(26));
		_models.SetBounds(P(12), P(46), num2 - P(24), num15 - P(58));
		bool flag = _models.Items.Count == 0;
		_lblEmpty.Visible = flag;
		_btnRestore.Visible = flag;
		if (flag)
		{
			_lblEmpty.SetBounds(P(14), P(52), num2 - P(28), P(40));
			_btnRestore.SetBounds((num2 - P(150)) / 2, P(96), P(150), P(36));
		}
		num10 += num15;
		if (_sp2 != null)
		{
			_sp2.SetBounds(num7, num10 + P(3), num2, P(8));
		}
		num10 += P(14);
		int num17 = num13 - P(14) - num10;
		if (num17 < P(60))
		{
			num17 = P(60);
		}
		_hintCard.SetBounds(num7, num10, num2, num17);
		_lblHint.SetBounds(P(16), P(44), num2 - P(32), num17 - P(52));
		_envCard.SetBounds(num7, num13, num2, P(126));
		_lblPath.SetBounds(P(16), P(44), num2 - P(32), P(18));
		_lblRoot.SetBounds(P(16), P(64), num2 - P(32), P(18));
		_lblPorts.SetBounds(P(16), P(84), num2 - P(32), P(18));
		_lblEngine.SetBounds(P(16), P(104), num2 - P(32), P(18));
		int numMinConsole = P(160);
		int numMaxConsole = Math.Max(numMinConsole, num6 - P(14) - P(334));
		int num18 = ((_hConsole > 0) ? _hConsole : (int)((double)num6 * 0.36));
		if (num18 < numMinConsole)
		{
			num18 = numMinConsole;
		}
		if (num18 > numMaxConsole)
		{
			num18 = numMaxConsole;
		}
		_hConsole = num18;
		_consoleCard.SetBounds(num8, num5, num9, num18);
		_console.SetBounds(P(16), P(46), num9 - P(32), num18 - P(60));
		if (_spConsole != null)
		{
			_spConsole.SetBounds(num8, num5 + num18 + P(3), num9, P(8));
		}
		int num19 = num5 + num18 + P(14);
		int num20 = num6 - num18 - P(14);
		int numAvailW = num9 - P(14);
		int numMinLog = P(200);
		int numMinMon = P(220);
		int num21;
		if (numAvailW < numMinLog + numMinMon)
		{
			num21 = Math.Max(P(120), numAvailW / 2);
		}
		else
		{
			float logRatio = _logRatio;
			if (logRatio < 0.05f || logRatio > 0.95f)
			{
				logRatio = 0.52f;
			}
			num21 = (int)((double)numAvailW * (double)logRatio);
			if (num21 < numMinLog)
			{
				num21 = numMinLog;
			}
			if (num21 > numAvailW - numMinMon)
			{
				num21 = numAvailW - numMinMon;
			}
			_logRatio = (float)num21 / (float)numAvailW;
		}
		_logCard.SetBounds(num8, num19, num21, num20);
		_log.SetBounds(P(16), P(46), num21 - P(32), num20 - P(60));
		int num22 = num8 + num21 + P(14);
		int num23 = num9 - num21 - P(14);
		_monCard.SetBounds(num22, num19, num23, num20);
		_btnApi.SetBounds(num23 - P(74), P(13), P(60), P(26));
		_mon.SetBounds(P(14), P(42), num23 - P(28), num20 - P(54));
		if (_spLogMon != null)
		{
			_spLogMon.SetBounds(num22 - P(11), num19, P(8), num20);
		}
		Card[] array = new Card[7] { _modeCard, _modelCard, _hintCard, _envCard, _consoleCard, _logCard, _monCard };
		for (int i = 0; i < array.Length; i++)
		{
			array[i].Invalidate();
		}
		if (!(Environment.GetEnvironmentVariable("STRATA_LAYOUT_DEBUG") == "1"))
		{
			return;
		}
		try
		{
			string contents = "scale=" + Theme.Scale + "\nmode=" + _modeCard.Top + "," + _modeCard.Height + "\nsp1=" + ((_sp1 != null) ? (_sp1.Top + "," + _sp1.Height) : "-") + "\nmodel=" + _modelCard.Top + "," + _modelCard.Height + "\nsp2=" + ((_sp2 != null) ? (_sp2.Top + "," + _sp2.Height) : "-") + "\nhint=" + _hintCard.Top + "," + _hintCard.Height + "\nclient=" + ClientSize.Width + "x" + ClientSize.Height;
			File.WriteAllText(Path.Combine(Path.GetTempPath(), "strata-layout.txt"), contents);
		}
		catch
		{
		}
	}

	private bool FitsLeft(int modeH, int modelH)
	{
		int num = P(22);
		int num2 = ClientSize.Height - P(88) - num;
		return modeH + P(14) + modelH + P(14) + P(60) + P(14) + P(126) <= num2;
	}

	private void DragModeHeight(int dy)
	{
		int num = _modeCard.Height + dy;
		int num2 = _modelCard.Height - dy;
		if (num >= P(140) && num2 >= P(120) && FitsLeft(num, num2))
		{
			_hMode = num;
			_hModel = num2;
			LayoutAll();
		}
	}

	private void DragModelHeight(int dy)
	{
		int num = _modelCard.Height + dy;
		if (num >= P(120) && FitsLeft(_modeCard.Height, num))
		{
			_hModel = num;
			LayoutAll();
		}
	}

	// 左栏与右栏之间的竖向分栏条（左右拖动）；左栏最小 P(360)，右栏至少 P(420)
	private void DragLeftWidth(int dx)
	{
		int minLeft = P(360);
		int maxLeft = Math.Min(P(640), Math.Max(minLeft, ClientSize.Width - P(22) - P(16) - P(22) - P(420)));
		int num = ((_wLeft > 0) ? _wLeft : minLeft) + dx;
		if (num < minLeft)
		{
			num = minLeft;
		}
		if (num > maxLeft)
		{
			num = maxLeft;
		}
		if (num != _wLeft)
		{
			_wLeft = num;
			LayoutAll();
		}
	}

	// 控制台与下方日志/监控之间的横向分栏条（上下拖动）
	private void DragConsoleHeight(int dy)
	{
		int num = ClientSize.Height - P(88) - P(22);
		int num2 = P(160);
		int num3 = Math.Max(num2, num - P(14) - P(334));
		int num4 = ((_hConsole > 0) ? _hConsole : _consoleCard.Height) + dy;
		if (num4 < num2)
		{
			num4 = num2;
		}
		if (num4 > num3)
		{
			num4 = num3;
		}
		if (num4 != _hConsole)
		{
			_hConsole = num4;
			LayoutAll();
		}
	}

	// 日志与监控之间的竖向分栏条（左右拖动）
	private void DragLogWidth(int dx)
	{
		int left = ((_wLeft > 0) ? _wLeft : P(360));
		int rightW = ClientSize.Width - (P(22) + left + P(16)) - P(22);
		int availW = rightW - P(14);
		int minLog = P(200);
		int minMon = P(220);
		int maxLog = Math.Max(minLog, availW - minMon);
		int num = _logCard.Width + dx;
		if (num < minLog)
		{
			num = minLog;
		}
		if (num > maxLog)
		{
			num = maxLog;
		}
		if (num != _logCard.Width && availW > 0)
		{
			_logRatio = (float)num / (float)availW;
			LayoutAll();
		}
	}

	private void SaveLayout()
	{
		try
		{
			Directory.CreateDirectory(Path.GetDirectoryName(LayoutFile));
			float num = ((Theme.Scale > 0f) ? Theme.Scale : 1f);
			string contents = "mode=" + (int)Math.Round((float)_modeCard.Height / num) + ";model=" + (int)Math.Round((float)_modelCard.Height / num) + ";left=" + (int)Math.Round((float)Math.Max(0, _wLeft) / num) + ";console=" + (int)Math.Round((float)Math.Max(0, _hConsole) / num) + ";log=" + (int)Math.Round(_logRatio * 100f) + "\n";
			File.WriteAllText(LayoutFile, contents, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
		}
		catch
		{
		}
	}

	private void LoadLayout()
	{
		try
		{
			if (!File.Exists(LayoutFile))
			{
				return;
			}
			string[] array = File.ReadAllText(LayoutFile).Trim().Split(';');
			foreach (string text in array)
			{
				int num = text.IndexOf('=');
				if (num <= 0)
				{
					continue;
				}
				string text2 = text.Substring(0, num).Trim();
				if (int.TryParse(text.Substring(num + 1).Trim(), out var result) && result > 0)
				{
					if (text2 == "mode")
					{
						_hMode = P(result);
					}
					else if (text2 == "model")
					{
						_hModel = P(result);
					}
					else if (text2 == "left")
					{
						_wLeft = P(result);
					}
					else if (text2 == "console")
					{
						_hConsole = P(result);
					}
					else if (text2 == "log" && result >= 10 && result <= 90)
					{
						_logRatio = (float)result / 100f;
					}
				}
			}
		}
		catch
		{
		}
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		base.OnPaint(e);
		Graphics graphics = e.Graphics;
		graphics.SmoothingMode = SmoothingMode.AntiAlias;
		if (_appIcon != null)
		{
			graphics.DrawImage(_appIcon, new Rectangle(P(22), P(22), P(44), P(44)));
		}
		TextRenderer.DrawText(graphics, "Strata 本地模型", Theme.Title, new Rectangle(P(80), P(20), P(460), P(30)), Theme.Text, TextFormatFlags.VerticalCenter);
		TextRenderer.DrawText(graphics, "本地大模型 · 启动 / 切换 / 卸载 · v1.0.4", Theme.UiSmall, new Rectangle(P(82), P(52), P(460), P(18)), Theme.Muted, TextFormatFlags.VerticalCenter);
	}

	private void DoStart()
	{
		if (!_startBusy && !_stopBusy)
		{
			ModelInfo modelInfo = _models.SelectedItem as ModelInfo;
			if (modelInfo == null)
			{
				modelInfo = ((Strata.All.Count > 0) ? Strata.All[0] : null);
			}
			if (modelInfo == null)
			{
				AppendConsole("[错误] 没有检测到任何模型配置（" + Strata.StrataDir + "\\strata-*.json）。", Theme.Err);
			}
			else if (_snap.Running && _snap.RunningPort == modelInfo.Port)
			{
				AppendConsole("模型已在运行（:" + modelInfo.Port + "），无需重复启动。", Theme.Warn);
				AppendLog("跳过：该模型已在运行。");
			}
			else if (_snap.Running && _snap.RunningPort != modelInfo.Port)
			{
				AppendConsole("切换模型：先停止 :" + _snap.RunningPort + " 上的模型，再启动 " + modelInfo.Name + "。", Theme.Warn);
				AppendLog("切换模型，先卸载旧模型。");
				_pendingStart = modelInfo;
				DoStop();
			}
			else
			{
				StartModel(modelInfo);
			}
		}
	}

	private void StartModel(ModelInfo m)
	{
		KillStaleLaunchers();
		AppendConsole("");
		AppendConsole("══ 启动 " + m.Name + " ══", Theme.Accent);
		AppendLog("启动：" + m.Name);
		_startBusy = true;
		UpdateButtons();
		string text = Path.Combine(Path.GetTempPath(), "strata-launch-" + m.Key + ".log");
		try
		{
			if (File.Exists(text))
			{
				File.Delete(text);
			}
		}
		catch
		{
		}
		string args = (string.IsNullOrEmpty(m.Bat) ? ("/c \"\"" + Strata.Python + "\" \"" + Path.Combine(Strata.StrataDir, "serve\\server.py") + "\" --engine strata --config \"" + m.ConfigPath + "\" --port " + m.Port + " > \"" + text + "\" 2>&1\"") : ("/c \"\"" + m.Bat + "\" > \"" + text + "\" 2>&1\""));
		AppendConsole("│ 输出将实时显示在此处（不再弹出单独窗口）", Theme.ConsoleDim);
		if (_runnerStart.RunDetached("cmd.exe", args, Strata.StrataDir, OnStartExit, (string msg) =>
		{
			AppendConsole("[错误] " + msg, Theme.Err);
			AppendLog("启动失败：" + msg);
			_startBusy = false;
			UpdateButtons();
		}))
		{
			_tail.Start(text, OnEngineLine);
		}
	}

	private void DoStop()
	{
		if (!_stopBusy)
		{
			AppendConsole("");
			AppendConsole("══ 停止 / 卸载模型 ══", Theme.Accent);
			AppendLog("执行卸载。");
			_stopBusy = true;
			UpdateButtons();
			_runnerStart.StopNow();
			KillStaleLaunchers();
			string args = "--no-pause";
			_runnerStop.Run(Strata.UnloadExe, args, Path.GetDirectoryName(Strata.UnloadExe), OnChildLine, OnStopExit, (string msg) =>
			{
				AppendConsole("[错误] " + msg, Theme.Err);
				AppendLog("卸载失败：" + msg);
				_stopBusy = false;
				UpdateButtons();
			});
		}
	}

	private void OnChildLine(string line, StreamKind kind)
	{
		if (IsDisposed)
		{
			return;
		}
		try
		{
			BeginInvoke((MethodInvoker)(() =>
			{
				AppendConsole(line, ClassifyLine(line, kind));
			}));
		}
		catch
		{
		}
	}

	private void OnStartExit(int code)
	{
		if (IsDisposed)
		{
			return;
		}
		try
		{
			BeginInvoke((MethodInvoker)(() =>
			{
				if (code == 0)
				{
					AppendConsole("── 启动器进程结束（退出码 0）──", Theme.Ok);
					AppendLog("启动器结束。");
				}
				else
				{
					AppendConsole("── 启动器进程结束，退出码 " + code + " ──", Theme.Warn);
					AppendLog("启动器结束，退出码 " + code + "。");
					string text = ((_models.SelectedItem is ModelInfo m) ? Diag.LastError(LogOf(m)) : "");
					if (text.Length > 0)
					{
						AppendConsole("[诊断] " + text, Theme.Err);
					}
				}
				_startBusy = false;
				UpdateButtons();
				StopTailSoon();
				RefreshSnapshot();
			}));
		}
		catch
		{
		}
	}

	private void OnStopExit(int code)
	{
		if (IsDisposed)
		{
			return;
		}
		try
		{
			BeginInvoke((MethodInvoker)(() =>
			{
				if (code == 0)
				{
					AppendConsole("── 卸载完成（退出码 0）──", Theme.Ok);
					AppendLog("卸载完成。");
				}
				else
				{
					AppendConsole("── 卸载结束，退出码 " + code + " ──", (code < 0) ? Theme.Warn : Theme.Err);
					AppendLog("卸载结束，退出码 " + code + "。");
				}
				_stopBusy = false;
				UpdateButtons();
				RefreshSnapshot();
				if (_pendingStart != null)
				{
					ModelInfo next = _pendingStart;
					_pendingStart = null;
					ThreadPool.QueueUserWorkItem((object s) =>
					{
						try
						{
							Thread.Sleep(1500);
						}
						catch
						{
						}
						try
						{
							BeginInvoke((MethodInvoker)(() =>
							{
								StartModel(next);
							}));
						}
						catch
						{
						}
					});
				}
			}));
		}
		catch
		{
		}
	}

	private static Color ClassifyLine(string line, StreamKind kind)
	{
		if (kind == StreamKind.Err)
		{
			return Color.FromArgb(232, 154, 150);
		}
		string text = line ?? "";
		if (text.IndexOf("[错误]", StringComparison.Ordinal) >= 0 || text.IndexOf("失败", StringComparison.Ordinal) >= 0)
		{
			return Theme.Err;
		}
		if (text.IndexOf("[警告]", StringComparison.Ordinal) >= 0 || text.IndexOf("警告", StringComparison.Ordinal) >= 0)
		{
			return Theme.Warn;
		}
		if (text.IndexOf("[完成]", StringComparison.Ordinal) >= 0 || text.IndexOf("已启动", StringComparison.Ordinal) >= 0 || text.IndexOf("已卸载", StringComparison.Ordinal) >= 0 || text.IndexOf("已关闭", StringComparison.Ordinal) >= 0)
		{
			return Theme.Ok;
		}
		if (text.IndexOf("[提示]", StringComparison.Ordinal) >= 0)
		{
			return Theme.ConsoleDim;
		}
		if (text.TrimStart().StartsWith("══", StringComparison.Ordinal))
		{
			return Theme.Accent;
		}
		return Theme.ConsoleText;
	}

	private void AppendConsole(string text)
	{
		AppendConsole(text, Theme.ConsoleText);
	}

	private void AppendConsole(string text, Color color)
	{
		if (_console.TextLength > 60000)
		{
			_console.Clear();
		}
		_console.SelectionStart = _console.TextLength;
		_console.SelectionLength = 0;
		_console.SelectionColor = color;
		_console.AppendText(text + Environment.NewLine);
		_console.SelectionStart = _console.TextLength;
		_console.ScrollToCaret();
	}

	private void AppendLog(string text)
	{
		if (_log.TextLength > 20000)
		{
			_log.Clear();
		}
		_log.SelectionStart = _log.TextLength;
		_log.SelectionColor = Theme.ConsoleDim;
		_log.AppendText(DateTime.Now.ToString("HH:mm:ss") + "  " + text + Environment.NewLine);
		_log.SelectionStart = _log.TextLength;
		_log.ScrollToCaret();
	}

	private void UpdateButtons()
	{
		_btnStart.Enabled = !_startBusy;
		_btnStop.Enabled = !_stopBusy;
		_btnRefresh.Enabled = true;
		_models.Enabled = true;
	}

	private void RefreshSnapshot()
	{
		_monitor.Punch(OnSnapshot);
	}

	private void OnSnapshot(Snapshot snap)
	{
		if (IsDisposed)
		{
			return;
		}
		try
		{
			BeginInvoke((MethodInvoker)(() =>
			{
				ApplySnapshot(snap);
			}));
		}
		catch
		{
		}
	}

	private void ApplySnapshot(Snapshot snap)
	{
		_snap = snap;
		_pill.SetState(snap.Running ? ("运行中 · " + snap.RunningPort) : "未运行", snap.Running ? Theme.Ok : Theme.Muted);
		_mon.Push(snap);
		_models.Invalidate();
		UpdateLiveConsole(snap);
		UpdateEnvLabels();
		SpeedLog(snap);
		if (_autoSelected || !snap.Running || snap.RunningPort <= 0)
		{
			return;
		}
		_autoSelected = true;
		ModelInfo modelInfo = Strata.ByPort(snap.RunningPort);
		if (modelInfo != null)
		{
			int num = _models.Items.IndexOf(modelInfo);
			if (num >= 0 && _models.SelectedIndex != num)
			{
				_models.SelectedIndex = num;
			}
		}
	}

	private void UpdateEnvLabels()
	{
		try
		{
			string installDir = EnvScan.InstallDir;
			_lblPath.Text = "安装目录  " + installDir + (EnvScan.InstallOk ? "（自动检测）" : "（未找到 serve\\server.py）");
			_lblRoot.Text = "模型目录  " + _modelRoot;
			List<int> list = EnvScan.Ports();
			if (list.Count > 0)
			{
				StringBuilder stringBuilder = new StringBuilder();
				for (int i = 0; i < list.Count; i++)
				{
					if (i > 0)
					{
						stringBuilder.Append(" / ");
					}
					stringBuilder.Append(PortOnline(list[i]) ? "●" : "○").Append(list[i]);
				}
				_lblPorts.Text = "端口  " + stringBuilder.ToString();
			}
			else
			{
				_lblPorts.Text = "端口  未检测到（strata-*.json 没有 port）";
			}
			string text = (string.IsNullOrEmpty(_snap.ApiEngine) ? "—" : _snap.ApiEngine);
			string text2 = ((EnvScan.GpuCount > 0) ? (ShortGpuName(EnvScan.GpuName) + " x" + EnvScan.GpuCount) : EnvScan.GpuName);
			_lblEngine.Text = "引擎  " + text + " · " + text2;
		}
		catch
		{
		}
	}

	private static string ShortGpuName(string full)
	{
		Match match = Regex.Match(full ?? "", "(V100|A100|H100|L40S?|A10G?|A30|A40|T4|3090|4090|RTX\\s?\\d{4})", RegexOptions.IgnoreCase);
		if (!match.Success)
		{
			return "GPU";
		}
		return match.Groups[1].Value.ToUpperInvariant();
	}

	private bool PortOnline(int port)
	{
		bool[] portState = _snap.PortState;
		if (portState == null)
		{
			return false;
		}
		for (int i = 0; i < Strata.All.Count && i < portState.Length; i++)
		{
			if (Strata.All[i].Port == port)
			{
				return portState[i];
			}
		}
		return false;
	}

	private void SpeedLog(Snapshot snap)
	{
		string text = (snap.LiveState ?? "").ToLowerInvariant();
		if (snap.ApiOk && (text == "reading" || text == "generating") && !((DateTime.Now - _speedAt).TotalSeconds < 10.0))
		{
			_speedAt = DateTime.Now;
			double num = ((snap.LivePromptTotal > 0.0) ? snap.LivePromptTotal : snap.LivePrompt) + snap.LiveGenerated;
			double num2 = ((snap.CtxWindow > 0.0) ? snap.CtxWindow : snap.CtxNative);
			string text2 = "";
			if (num2 > 0.0)
			{
				text2 = " · 上下文 " + FmtTok(num) + " / " + FmtTok(num2) + "（" + (num / num2 * 100.0).ToString("0") + "%）";
			}
			string text3 = ((text == "reading") ? "读取中" : PhaseText(snap.LivePhase));
			AppendConsole("[速度] 读取 " + FmtSpeed(snap.LiveReadTokS) + " · 思考 " + FmtSpeed(snap.LiveTokS) + " 词元/秒" + text2 + " · " + text3, Theme.Engine);
		}
	}

	private static string PhaseText(string phase)
	{
		string text = (phase ?? "").ToLowerInvariant();
		if (text.IndexOf("think", StringComparison.Ordinal) >= 0)
		{
			return "思考中";
		}
		if (text.IndexOf("answer", StringComparison.Ordinal) >= 0)
		{
			return "作答中";
		}
		if (text.IndexOf("tool", StringComparison.Ordinal) >= 0)
		{
			return "调用工具";
		}
		if (text.Length <= 0)
		{
			return "生成中";
		}
		return phase;
	}

	private static string FmtSpeed(double v)
	{
		if (!(v > 0.0))
		{
			return "—";
		}
		return v.ToString("0.0");
	}

	private static string FmtTok(double v)
	{
		if (!(v >= 1000.0))
		{
			return v.ToString("0");
		}
		return (v / 1000.0).ToString("0.#") + "k";
	}

	private void UpdateLiveConsole(Snapshot snap)
	{
		if (!snap.Running || snap.RunningPort <= 0)
		{
			UpdateLiveConsoleStarting();
			return;
		}
		bool flag = _live.Active && snap.RunningPort == _livePort && _liveLog.Length > 0;
		if (flag && (DateTime.Now - _liveChecked).TotalSeconds < 15.0)
		{
			return;
		}
		_liveChecked = DateTime.Now;
		string text = EngineLogFinder.ForPort(snap.RunningPort);
		if (string.IsNullOrEmpty(text) || !File.Exists(text))
		{
			if (!flag && (DateTime.Now - _liveFindTick).TotalSeconds >= 10.0)
			{
				_liveFindTick = DateTime.Now;
				AppendConsole("[引擎] 正在查找 :" + snap.RunningPort + " 的引擎日志 ...", Theme.ConsoleDim);
			}
			return;
		}
		if (_live.Active && string.Equals(text, _liveLog, StringComparison.OrdinalIgnoreCase))
		{
			_livePort = snap.RunningPort;
			return;
		}
		_livePort = snap.RunningPort;
		_liveLog = text;
		_liveFindTick = DateTime.MinValue;
		AppendConsole("");
		AppendConsole("══ 实时引擎日志 :" + snap.RunningPort + " ══", Theme.Accent);
		AppendConsole("│ " + text, Theme.ConsoleDim);
		AppendConsole("│ 不管模型是本界面、桌面快捷方式还是其他入口启动/重启的，这里都实时跟着显示。", Theme.ConsoleDim);
		_live.Start(text, OnLiveLine, OnLiveRestart);
	}

	private void UpdateLiveConsoleStarting()
	{
		if ((DateTime.Now - _liveScan).TotalSeconds < 3.0)
		{
			return;
		}
		_liveScan = DateTime.Now;
		string text = EngineLogFinder.ForStarting(out var port);
		if (!string.IsNullOrEmpty(text) && File.Exists(text))
		{
			if (_live.Active && string.Equals(text, _liveLog, StringComparison.OrdinalIgnoreCase))
			{
				_livePort = port;
				return;
			}
			_livePort = port;
			_liveLog = text;
			_liveFindTick = DateTime.MinValue;
			AppendConsole("");
			AppendConsole("══ 引擎加载中（实时日志）══", Theme.Accent);
			AppendConsole("│ " + text, Theme.ConsoleDim);
			AppendConsole("│ 模型正由外部入口启动/重启，加载进度实时显示在这里。", Theme.ConsoleDim);
			_live.Start(text, OnLiveLine, OnLiveRestart);
		}
		else
		{
			if (_live.Active || _liveLog.Length > 0)
			{
				_live.Stop();
				_liveLog = "";
				_livePort = -1;
				AppendConsole("[引擎] 模型已停止，实时日志断开（下次启动会自动接上）。", Theme.Muted);
			}
			_liveChecked = DateTime.MinValue;
		}
	}

	private void OnLiveLine(string line)
	{
		if (IsDisposed)
		{
			return;
		}
		try
		{
			BeginInvoke((MethodInvoker)(() =>
			{
				AppendConsole("│ " + line, ClassifyEngine(line));
			}));
		}
		catch
		{
		}
	}

	private void OnLiveRestart()
	{
		if (IsDisposed)
		{
			return;
		}
		try
		{
			BeginInvoke((MethodInvoker)(() =>
			{
				AppendConsole("[引擎] 日志被重写（引擎重启），已从新内容继续实时跟踪。", Theme.Warn);
			}));
		}
		catch
		{
		}
	}

	private static void KillStaleLaunchers()
	{
		try
		{
			Process[] processesByName = Process.GetProcessesByName("Strata启动模型");
			foreach (Process process in processesByName)
			{
				try
				{
					if (!process.HasExited)
					{
						process.Kill();
					}
				}
				catch
				{
				}
			}
		}
		catch
		{
		}
	}

	private void OnEngineLine(string line)
	{
		if (IsDisposed)
		{
			return;
		}
		try
		{
			BeginInvoke((MethodInvoker)(() =>
			{
				AppendConsole("│ " + line, ClassifyEngine(line));
			}));
		}
		catch
		{
		}
	}

	private static Color ClassifyEngine(string line)
	{
		string text = line ?? "";
		if (text.IndexOf("cannot pin", StringComparison.OrdinalIgnoreCase) >= 0 || text.IndexOf("EngineDied", StringComparison.OrdinalIgnoreCase) >= 0 || text.IndexOf("error", StringComparison.OrdinalIgnoreCase) >= 0 || text.IndexOf("failed", StringComparison.OrdinalIgnoreCase) >= 0 || text.IndexOf("exit code", StringComparison.OrdinalIgnoreCase) >= 0)
		{
			return Theme.Err;
		}
		if (text.IndexOf("ready", StringComparison.OrdinalIgnoreCase) >= 0 || text.IndexOf("engine started", StringComparison.OrdinalIgnoreCase) >= 0 || text.IndexOf("loaded", StringComparison.OrdinalIgnoreCase) >= 0 || text.IndexOf("listening", StringComparison.OrdinalIgnoreCase) >= 0)
		{
			return Theme.Ok;
		}
		if (text.IndexOf("warning", StringComparison.OrdinalIgnoreCase) >= 0 || text.IndexOf("warn", StringComparison.OrdinalIgnoreCase) >= 0)
		{
			return Theme.Warn;
		}
		return Theme.Engine;
	}

	private void StopTailSoon()
	{
		ThreadPool.QueueUserWorkItem((object s) =>
		{
			try
			{
				Thread.Sleep(2500);
			}
			catch
			{
			}
			_tail.Stop();
		});
	}

	private void DiagnoseOnStart()
	{
		ThreadPool.QueueUserWorkItem((object s) =>
		{
			string text = Diag.GpuProbe();
			bool flag = false;
			foreach (ModelInfo item in Strata.All)
			{
				if (Diag.PortUp(item.Port))
				{
					flag = true;
					break;
				}
			}
			string lastErr = "";
			string text2 = "";
			if (!flag)
			{
				foreach (ModelInfo item2 in Strata.All)
				{
					string text3 = Diag.LastError(LogOf(item2));
					if (text3.Length > 0)
					{
						lastErr = text3;
						text2 = item2.Name;
					}
				}
			}
			StringBuilder stringBuilder = new StringBuilder();
			stringBuilder.Append("[检测 " + DateTime.Now.ToString("HH:mm:ss") + "] GPU：" + text);
			if (lastErr.Length > 0)
			{
				stringBuilder.Append("\n[检测] 历史上最近一次引擎崩溃（" + text2 + "）：" + lastErr);
			}
			string text4 = stringBuilder.ToString();
			if (IsDisposed)
			{
				return;
			}
			try
			{
				BeginInvoke((MethodInvoker)(() =>
				{
					string[] array = text4.Split('\n');
					for (int i = 0; i < array.Length; i++)
					{
						string text5 = array[i].Trim();
						if (text5.Length > 0)
						{
							AppendConsole(text5, (lastErr.Length > 0 && text5.StartsWith("[检测] 最近")) ? Theme.Err : Theme.Warn);
						}
					}
					AppendLog("已自动检测运行环境。");
				}));
			}
			catch
			{
			}
		});
	}

	private static string LogOf(ModelInfo m)
	{
		if (string.IsNullOrEmpty(m.LogPath))
		{
			return Logs.For(m.Key);
		}
		return m.LogPath;
	}

	private static string LoadModelRoot()
	{
		try
		{
			if (File.Exists(SettingsFile))
			{
				string text = File.ReadAllText(SettingsFile).Trim();
				if (text.Length > 0 && Directory.Exists(text))
				{
					return text;
				}
			}
		}
		catch
		{
		}
		return EnvScan.ModelRoot;
	}

	private void SaveModelRoot(string root)
	{
		try
		{
			Directory.CreateDirectory(Path.GetDirectoryName(SettingsFile));
			File.WriteAllText(SettingsFile, root);
		}
		catch
		{
		}
	}

	private static string LoadMonitorBase()
	{
		try
		{
			if (File.Exists(MonitorFile))
			{
				string text = File.ReadAllText(MonitorFile).Trim();
				if (text.Length > 0 && !text.Equals("auto", StringComparison.OrdinalIgnoreCase))
				{
					return text;
				}
			}
		}
		catch
		{
		}
		return "";
	}

	private static void SaveMonitorBase(string url)
	{
		try
		{
			Directory.CreateDirectory(Path.GetDirectoryName(MonitorFile));
			File.WriteAllText(MonitorFile, string.IsNullOrEmpty(url) ? "auto" : url);
		}
		catch
		{
		}
	}

	private void OnMonitorSettings()
	{
		using MonitorSettingsDialog monitorSettingsDialog = new MonitorSettingsDialog(_monitor.ApiBase);
		if (monitorSettingsDialog.ShowDialog(this) == DialogResult.OK)
		{
			_monitor.ApiBase = monitorSettingsDialog.BaseUrl;
			SaveMonitorBase(monitorSettingsDialog.BaseUrl);
			string text = (string.IsNullOrEmpty(monitorSettingsDialog.BaseUrl) ? "自适应" : monitorSettingsDialog.BaseUrl);
			AppendConsole("监控接口已切换为：" + text, Theme.Accent);
			AppendLog("监控接口：" + text);
			RefreshSnapshot();
		}
	}

	private void UpdateDeleteState()
	{
		ModelInfo modelInfo = _models.SelectedItem as ModelInfo;
		_btnDel.Enabled = modelInfo != null && !_startBusy && !_stopBusy;
	}

	private static void SaveAddedModels()
	{
		try
		{
			Directory.CreateDirectory(Path.GetDirectoryName(ModelsFile));
			StringBuilder stringBuilder = new StringBuilder();
			foreach (ModelInfo item in Strata.All)
			{
				if (item.Removable)
				{
					stringBuilder.Append(item.Key).Append('\t').Append(item.Name)
						.Append('\t')
						.Append(item.Port)
						.Append('\t')
						.Append(item.ConfigPath)
						.Append('\t')
						.Append(item.LogPath)
						.Append('\t')
						.Append(item.Brief)
						.Append('\n');
				}
			}
			File.WriteAllText(ModelsFile, stringBuilder.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
		}
		catch
		{
		}
	}

	private void LoadAddedModels()
	{
		try
		{
			if (!File.Exists(ModelsFile))
			{
				return;
			}
			string[] array = File.ReadAllLines(ModelsFile, Encoding.UTF8);
			foreach (string text in array)
			{
				if (text.Trim().Length == 0)
				{
					continue;
				}
				string[] array2 = text.Split('\t');
				if (array2.Length < 5 || !int.TryParse(array2[2], out var result) || !File.Exists(array2[3]))
				{
					continue;
				}
				ModelInfo modelInfo = new ModelInfo(array2[0], array2[1], array2[3], "http://127.0.0.1:" + result + "/v1", result, "新增", (array2.Length > 5) ? array2[5] : "", null);
				modelInfo.ConfigPath = array2[3];
				modelInfo.LogPath = array2[4];
				modelInfo.Removable = true;
				bool flag = false;
				foreach (ModelInfo item in Strata.All)
				{
					if (string.Equals(item.ConfigPath, modelInfo.ConfigPath, StringComparison.OrdinalIgnoreCase))
					{
						flag = true;
					}
				}
				if (!flag)
				{
					Strata.All.Add(modelInfo);
					_models.Items.Add(modelInfo);
				}
			}
		}
		catch
		{
		}
	}

	private static void SaveHidden(List<string> keys)
	{
		try
		{
			Directory.CreateDirectory(Path.GetDirectoryName(HiddenFile));
			File.WriteAllText(HiddenFile, string.Join("\n", keys.ToArray()), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
		}
		catch
		{
		}
	}

	private static List<string> LoadHiddenKeys()
	{
		List<string> list = new List<string>();
		try
		{
			if (!File.Exists(HiddenFile))
			{
				return list;
			}
			string[] array = File.ReadAllLines(HiddenFile, Encoding.UTF8);
			for (int i = 0; i < array.Length; i++)
			{
				string text = array[i].Trim();
				if (text.Length > 0 && !list.Contains(text))
				{
					list.Add(text);
				}
			}
		}
		catch
		{
		}
		return list;
	}

	private void LoadHidden()
	{
		List<string> list = LoadHiddenKeys();
		bool flag = false;
		foreach (string item in list)
		{
			for (int num = Strata.All.Count - 1; num >= 0; num--)
			{
				if (Strata.All[num].Key == item && !Strata.All[num].Removable)
				{
					Strata.All.RemoveAt(num);
					_models.Items.RemoveAt(num);
					flag = true;
				}
			}
		}
		if (flag)
		{
			UpdateDeleteState();
		}
	}

	private void HideModel(ModelInfo m)
	{
		List<string> list = LoadHiddenKeys();
		if (!list.Contains(m.Key))
		{
			list.Add(m.Key);
		}
		SaveHidden(list);
		int num = _models.Items.IndexOf(m);
		Strata.All.Remove(m);
		_models.Items.Remove(m);
		if (num >= 0 && _models.Items.Count > 0)
		{
			_models.SelectedIndex = Math.Min(num, _models.Items.Count - 1);
		}
		AppendConsole("[已隐藏] " + m.Name + "：从列表移除（内置项，可通过「选择地址」再添加回来）。", Theme.Warn);
		AppendLog("隐藏模型：" + m.Name);
		LayoutAll();
		UpdateDeleteState();
		RefreshSnapshot();
	}

	private void RestoreBuiltins()
	{
		SaveHidden(new List<string>());
		EnvScan.Rescan();
		Strata.RefreshModels();
		int num = 0;
		foreach (ModelInfo item in Strata.All)
		{
			if (_models.Items.IndexOf(item) < 0)
			{
				_models.Items.Add(item);
				num++;
			}
		}
		if (_models.Items.Count > 0 && _models.SelectedIndex < 0)
		{
			_models.SelectedIndex = 0;
		}
		AppendConsole("[恢复] 已按本机 strata-*.json 重新检测模型（新增 " + num + " 个）。", Theme.Ok);
		AppendLog("重新检测模型：" + num);
		UpdateEnvLabels();
		LayoutAll();
		UpdateDeleteState();
		RefreshSnapshot();
	}

	private void OnDeleteModel()
	{
		if (!(_models.SelectedItem is ModelInfo modelInfo) || _startBusy || _stopBusy)
		{
			return;
		}
		if (_snap.Running && _snap.RunningPort == modelInfo.Port)
		{
			MessageBox.Show(this, "这个模型正在运行，先点「停止」再删除。", "删除模型", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
		}
		else if (!modelInfo.Removable)
		{
			if (MessageBox.Show(this, "「" + modelInfo.Name + "」是内置模型。\n\n要把这条从列表里移除（隐藏）吗？\n模型文件和配置都不动，以后用「选择地址」还能加回来。", "移除内置模型", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
			{
				HideModel(modelInfo);
			}
		}
		else
		{
			if (MessageBox.Show(this, "从列表中删除「" + modelInfo.Name + "」？\n（只移除这条记录，磁盘上的模型文件不动）", "删除模型", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
			{
				return;
			}
			bool flag = false;
			if (!string.IsNullOrEmpty(modelInfo.ConfigPath) && File.Exists(modelInfo.ConfigPath))
			{
				flag = MessageBox.Show(this, "同时删除它的配置文件吗？\n\n" + modelInfo.ConfigPath + "\n\n选「否」只从列表移除，配置文件保留。", "删除配置文件", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
			}
			int num = _models.Items.IndexOf(modelInfo);
			Strata.All.Remove(modelInfo);
			_models.Items.Remove(modelInfo);
			SaveAddedModels();
			if (num >= 0 && _models.Items.Count > 0)
			{
				_models.SelectedIndex = Math.Min(num, _models.Items.Count - 1);
			}
			AppendConsole("[已删除] " + modelInfo.Name + "：已从列表移除。", Theme.Warn);
			AppendLog("删除模型：" + modelInfo.Name);
			if (flag)
			{
				try
				{
					File.Delete(modelInfo.ConfigPath);
					AppendConsole("│ 配置文件已删除：" + modelInfo.ConfigPath, Theme.Muted);
					AppendLog("删除配置：" + Path.GetFileName(modelInfo.ConfigPath));
				}
				catch (Exception ex)
				{
					AppendConsole("│ 删除配置失败：" + ex.Message, Theme.Err);
				}
			}
			LayoutAll();
			UpdateDeleteState();
			RefreshSnapshot();
		}
	}

	private void AddByPath(string file)
	{
		if (!File.Exists(file))
		{
			AppendConsole("[错误] 找不到文件：" + file, Theme.Err);
			return;
		}
		FoundModel foundModel = new FoundModel();
		foundModel.Path = Path.GetDirectoryName(file);
		string text = Path.GetFileNameWithoutExtension(file);
		int num = text.LastIndexOf("-of-", StringComparison.OrdinalIgnoreCase);
		if (num > 1)
		{
			int num2 = text.LastIndexOf('-', num - 1);
			if (num2 > 1)
			{
				text = text.Substring(0, num2);
			}
		}
		foundModel.Name = text;
		foundModel.File = file;
		try
		{
			foundModel.Bytes = new FileInfo(file).Length;
		}
		catch
		{
		}
		foundModel.Shards = 1;
		TryAddModel(foundModel, null);
	}

	private static string DefaultNameOf(FoundModel fm, ModelConfig mc)
	{
		if (mc != null && !string.IsNullOrEmpty(mc.DisplayName))
		{
			return mc.DisplayName;
		}
		if (mc != null && !string.IsNullOrEmpty(mc.ModelName))
		{
			return Strata.Prettify(mc.ModelName);
		}
		return Strata.Prettify(fm.Name);
	}

	private void OnRenameModel()
	{
		if (!(_models.SelectedItem is ModelInfo modelInfo))
		{
			return;
		}
		using NameDialog nameDialog = new NameDialog("重命名模型", "模型名称（可以自由填写，空格、连字符、中文都可以）", modelInfo.Name);
		if (nameDialog.ShowDialog(this) != DialogResult.OK)
		{
			return;
		}
		string text = nameDialog.ModelName;
		if (text.Length == 0)
		{
			MessageBox.Show(this, "名称不能为空。", "重命名模型", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
			return;
		}
		bool flag = false;
		if (!string.IsNullOrEmpty(modelInfo.ConfigPath) && File.Exists(modelInfo.ConfigPath))
		{
			flag = ConfigGen.SetDisplayName(modelInfo.ConfigPath, text);
		}
		modelInfo.Name = text;
		if (modelInfo.Removable)
		{
			SaveAddedModels();
		}
		_models.Refresh();
		if (flag)
		{
			AppendConsole("[重命名] " + text + "（已写入配置 " + Path.GetFileName(modelInfo.ConfigPath) + " 的 display_name）", Theme.Ok);
			AppendLog("重命名模型：" + text);
		}
		else
		{
			AppendConsole("[重命名] " + text + "（配置文件不存在或写入失败，只在本次列表生效）", Theme.Warn);
			AppendLog("重命名模型（未持久化）：" + text);
		}
	}

	private void TryAddModel(FoundModel fm, string wantedName)
	{
		AppendConsole("");
		AppendConsole("══ 校验模型：" + fm.Name + " ══", Theme.Accent);
		AppendConsole("│ " + fm.Path + "   " + fm.SizeText, Theme.ConsoleDim);
		if (wantedName == null)
		{
			wantedName = "";
		}
		wantedName = wantedName.Trim();
		ModelConfig modelConfig = ModelSupport.Find(fm);
		if (wantedName.Length == 0)
		{
			wantedName = DefaultNameOf(fm, modelConfig);
		}
		if (modelConfig == null)
		{
			AppendConsole("[未找到配置] " + fm.Name + "：" + Strata.StrataDir + "\\strata-*.json 里没有引用它的配置。", Theme.Warn);
			if (MessageBox.Show(this, "没有找到这个模型的 strata 配置。\n\n模型：" + fm.Name + "\n目录：" + fm.Path + "\n\n是否按模板自动生成一份配置？（会写进 " + Strata.StrataDir + "\\strata-<名字>.json，生成后仍可手工修改）", "自动生成配置", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
			{
				AppendLog("已取消自动生成：" + fm.Name);
				AppendConsole("[取消] 没有生成配置。", Theme.Muted);
				return;
			}
			GgufInfo ggufInfo = ConfigGen.ReadGguf(fm.File);
			string text = ConfigGen.PickTemplate(ggufInfo.Arch);
			if (text == null)
			{
				AppendConsole("[失败] 一个现成配置都没有，无法作为模板。", Theme.Err);
				AppendLog("自动生成失败：没有模板。");
				return;
			}
			int port = ConfigGen.FreePort(8090);
			string contents = ConfigGen.Generate(text, ggufInfo, wantedName, port, out var notes);
			string basePath = Path.Combine(Strata.StrataDir, "strata-" + ConfigGen.Slug(wantedName));
			string text2 = basePath + ".json";
			int suffix = 1;
			while (File.Exists(text2))
			{
				string existing = "";
				try
				{
					existing = File.ReadAllText(text2, Encoding.UTF8);
				}
				catch
				{
				}
				if (existing.IndexOf(Path.GetFileName(fm.File), StringComparison.OrdinalIgnoreCase) >= 0)
				{
					break;
				}
				suffix++;
				text2 = basePath + "-" + suffix + ".json";
			}
			try
			{
				Directory.CreateDirectory(Strata.StrataDir);
				if (File.Exists(text2))
				{
					try
					{
						File.Copy(text2, text2 + ".bak-" + DateTime.Now.ToString("yyyyMMdd-HHmmss"), overwrite: true);
					}
					catch
					{
					}
				}
				File.WriteAllText(text2, contents, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
			}
			catch (Exception ex)
			{
				AppendConsole("[失败] 写配置出错：" + ex.Message, Theme.Err);
				AppendLog("自动生成失败：" + ex.Message);
				return;
			}
			AppendConsole("│ 模板：" + Path.GetFileName(text) + "   arch=" + ((ggufInfo.Arch.Length > 0) ? ggufInfo.Arch : "(未知)") + "   ctx=" + ((ggufInfo.ContextTokens > 0) ? ggufInfo.ContextTokens.ToString() : "默认") + "   端口=" + port, Theme.ConsoleDim);
			AppendConsole("│ 已生成：" + text2, Theme.Ok);
			if (notes.Length > 0)
			{
				AppendConsole("│ 注意：" + notes, Theme.Warn);
			}
			AppendLog("已生成配置：" + Path.GetFileName(text2));
			modelConfig = ModelSupport.Find(fm);
			if (modelConfig == null)
			{
				AppendConsole("[失败] 生成后仍匹配不上，配置可能需要手工调整。", Theme.Err);
				return;
			}
		}
		string shownName = ((modelConfig.DisplayName.Length > 0) ? modelConfig.DisplayName : Strata.Prettify((modelConfig.ModelName.Length > 0) ? modelConfig.ModelName : fm.Name));
		if (wantedName.Length > 0 && !string.Equals(wantedName, shownName, StringComparison.Ordinal) && !string.IsNullOrEmpty(modelConfig.Path) && File.Exists(modelConfig.Path))
		{
			if (ConfigGen.SetDisplayName(modelConfig.Path, wantedName))
			{
				modelConfig.DisplayName = wantedName;
				shownName = wantedName;
				AppendConsole("│ 显示名称：" + wantedName, Theme.Ok);
			}
		}
		foreach (ModelInfo item in Strata.All)
		{
			if (string.Equals(item.ConfigPath, modelConfig.Path, StringComparison.OrdinalIgnoreCase))
			{
				if (!string.Equals(item.Name, shownName, StringComparison.Ordinal))
				{
					item.Name = shownName;
					SaveAddedModels();
					_models.Invalidate();
					AppendConsole("[已重命名] " + shownName + " 对应 " + Path.GetFileName(modelConfig.Path), Theme.Ok);
					AppendLog("重命名模型：" + shownName);
				}
				else
				{
					AppendConsole("[已在列表] " + fm.Name + " 对应 " + Path.GetFileName(modelConfig.Path) + "，无需重复添加。", Theme.Warn);
					AppendLog("已在列表：" + fm.Name);
				}
				return;
			}
		}
		foreach (ModelInfo item2 in Strata.All)
		{
			if (item2.Port == modelConfig.Port)
			{
				AppendConsole("[端口冲突] " + fm.Name + " 的配置用的是 :" + modelConfig.Port + "，已被「" + item2.Name + "」占用。", Theme.Err);
				AppendLog("端口冲突：" + fm.Name);
				return;
			}
		}
		ModelInfo modelInfo = new ModelInfo(Path.GetFileNameWithoutExtension(modelConfig.Path).Replace("strata-", ""), shownName, modelConfig.ModelRef, "http://127.0.0.1:" + modelConfig.Port + "/v1", modelConfig.Port, "新增", fm.SizeText + " · " + fm.Shards + " 片", null);
		modelInfo.ConfigPath = modelConfig.Path;
		modelInfo.LogPath = modelConfig.Log;
		modelInfo.Removable = true;
		Strata.All.Add(modelInfo);
		_models.Items.Add(modelInfo);
		_models.SelectedIndex = _models.Items.Count - 1;
		SaveAddedModels();
		List<string> list = LoadHiddenKeys();
		if (list.Remove(modelInfo.Key))
		{
			SaveHidden(list);
		}
		LayoutAll();
		UpdateDeleteState();
		RefreshSnapshot();
		AppendConsole("[支持] 已加入列表：" + modelInfo.Name + "（:" + modelInfo.Port + "，配置 " + Path.GetFileName(modelConfig.Path) + "）", Theme.Ok);
		AppendLog("已添加模型：" + modelInfo.Name);
	}

	private void OnPickFolder()
	{
		using FolderBrowserDialog folderBrowserDialog = new FolderBrowserDialog();
		folderBrowserDialog.Description = "选择 Strata 模型所在目录（会自动向下搜索 5 层）";
		folderBrowserDialog.ShowNewFolderButton = false;
		try
		{
			folderBrowserDialog.SelectedPath = _modelRoot;
		}
		catch
		{
		}
		if (folderBrowserDialog.ShowDialog(this) == DialogResult.OK)
		{
			_modelRoot = folderBrowserDialog.SelectedPath;
			SaveModelRoot(_modelRoot);
			_lblPath.Text = "模型目录  " + _modelRoot;
			ScanAndShow(_modelRoot);
		}
	}

	private void ScanAndShow(string root)
	{
		AppendConsole("");
		AppendConsole("══ 扫描模型目录 ══", Theme.Accent);
		AppendConsole("│ " + root + "（最多 5 层，查找 *.gguf）", Theme.ConsoleDim);
		AppendLog("扫描：" + root);
		ThreadPool.QueueUserWorkItem((object st) =>
		{
			List<FoundModel> list = ModelScanner.Scan(root, 5);
			if (IsDisposed)
			{
				return;
			}
			try
			{
				BeginInvoke((MethodInvoker)(() =>
				{
					AppendConsole((list.Count > 0) ? ("│ 找到 " + list.Count + " 个模型。") : "│ 没找到 .gguf 模型文件。", (list.Count > 0) ? Theme.Ok : Theme.Warn);
					AppendLog("扫描完成：" + list.Count + " 个。");
					using ScanDialog scanDialog = new ScanDialog(root, list);
					if (scanDialog.ShowDialog(this) == DialogResult.OK && scanDialog.Selected != null)
					{
						FoundModel foundModel = scanDialog.Selected;
						ModelConfig modelConfig = ModelSupport.Find(foundModel);
						string text = DefaultNameOf(foundModel, modelConfig);
						using NameDialog nameDialog = new NameDialog("模型名称", "给这个模型起个名字（可以自由填写）", text);
						if (nameDialog.ShowDialog(this) == DialogResult.OK && nameDialog.ModelName.Length > 0)
						{
							TryAddModel(foundModel, nameDialog.ModelName);
						}
						else
						{
							AppendConsole("[取消] 没有添加模型。", Theme.Muted);
						}
					}
				}));
			}
			catch
			{
			}
		});
	}

	private void DrawModelItem(object sender, DrawItemEventArgs e)
	{
		if (e.Index < 0 || e.Index >= _models.Items.Count)
		{
			return;
		}
		ModelInfo modelInfo = (ModelInfo)_models.Items[e.Index];
		Graphics graphics = e.Graphics;
		graphics.SmoothingMode = SmoothingMode.AntiAlias;
		bool flag = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
		bool flag2 = _snap.Running && _snap.RunningPort == modelInfo.Port;
		Rectangle r = new Rectangle(e.Bounds.X + 4, e.Bounds.Y + 3, e.Bounds.Width - 10, e.Bounds.Height - 8);
		Theme.FillRound(graphics, r, 9, flag ? Color.FromArgb(46, 51, 61) : Theme.CardAlt);
		if (flag)
		{
			Theme.StrokeRound(graphics, r, 9, Color.FromArgb(122, 98, 74));
			using SolidBrush brush = new SolidBrush(Theme.Accent);
			graphics.FillRectangle(brush, new Rectangle(r.X + 1, r.Y + 9, P(3), r.Height - P(18)));
		}
		TextRenderer.DrawText(graphics, modelInfo.Name, flag ? Theme.UiBold : Theme.Ui, new Rectangle(r.X + P(16), r.Y + P(8), r.Width - P(26), P(22)), Theme.Text, TextFormatFlags.EndEllipsis | TextFormatFlags.VerticalCenter);
		string text = modelInfo.Port + "  ·  " + modelInfo.Brief;
		TextRenderer.DrawText(graphics, text, Theme.UiSmall, new Rectangle(r.X + P(16), r.Y + P(32), r.Width - P(96), P(18)), Theme.Muted, TextFormatFlags.EndEllipsis | TextFormatFlags.VerticalCenter);
		string text2 = (flag2 ? "运行中" : modelInfo.Tag);
		Color color = (flag2 ? Theme.Ok : Theme.Accent);
		Rectangle rectangle = new Rectangle(r.Right - P(68), r.Y + P(31), P(56), P(20));
		Theme.FillRound(graphics, rectangle, P(10), Color.FromArgb(flag2 ? 34 : 26, color));
		TextRenderer.DrawText(graphics, text2, Theme.UiSmall, rectangle, color, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
	}
}

