using System;
using System.IO;
using System.Text;
using System.Windows.Forms;

internal static class TestRunner
{
	[STAThread]
	private static int Main(string[] args)
	{
		Console.OutputEncoding = Encoding.UTF8;
		string gguf = args.Length > 0 ? args[0] : @"I:\Strata-data\models\Qwen4-35B-A3B-IQ4_XS\Qwen4-35B-A3B-UD-IQ4_XS-00001-of-00002.gguf";
		string name = args.Length > 1 ? args[1] : "Qwen 4 35BA3B Abliterated-UD-IQ4XS";
		GgufInfo g = ConfigGen.ReadGguf(gguf);
		Console.WriteLine("arch=" + g.Arch + " ctx=" + g.ContextTokens + " vision=" + g.HasVision + " mmproj=" + g.MmprojPath + " hasPle=" + g.HasPle);
		Console.WriteLine("pleShard=" + ConfigGen.FindPleShard(gguf));
		Console.WriteLine("dataRoot=" + ConfigGen.FindDataRoot(gguf));
		Console.WriteLine("pack=" + ConfigGen.FindPack(gguf));
		string template = ConfigGen.PickTemplate(g.Arch);
		Console.WriteLine("template=" + template);
		string notes;
		string json = ConfigGen.Generate(template, g, name, 8090, out notes);
		string outPath = Path.Combine(Path.GetTempPath(), "strata-gen-test.json");
		File.WriteAllText(outPath, json, new UTF8Encoding(false));
		Console.WriteLine("notes=" + notes);
		Console.WriteLine("wrote " + outPath);
		// SetDisplayName round-trip on a temp copy
		string tmp = Path.Combine(Path.GetTempPath(), "strata-displayname-test.json");
		File.WriteAllText(tmp, json, new UTF8Encoding(false));
		bool ok1 = ConfigGen.SetDisplayName(tmp, "测试 名称 A-B");
		bool ok2 = ConfigGen.SetDisplayName(tmp, name);
		string after = File.ReadAllText(tmp, Encoding.UTF8);
		Console.WriteLine("SetDisplayName ok=" + ok1 + "/" + ok2 + " contains=" + after.Contains("\"display_name\": \"" + name + "\""));
		// NameDialog basic construction test
		using (NameDialog d = new NameDialog("t", "l", "abc"))
		{
			Console.WriteLine("NameDialog name=" + d.ModelName);
		}
		// Launcher list after config change
		Strata.RefreshModels();
		foreach (ModelInfo m in Strata.All)
		{
			Console.WriteLine("LIST key=" + m.Key + " name=[" + m.Name + "] port=" + m.Port + " cfg=" + m.ConfigPath);
		}
		return 0;
	}
}
