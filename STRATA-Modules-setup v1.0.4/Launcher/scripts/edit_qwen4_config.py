import json, shutil, datetime
p = r"C:\Strata\strata-qwen4-iq4xs.json"
shutil.copyfile(p, p + ".bak-20261214-displayname")
cfg = json.load(open(p, encoding="utf-8"))
cfg["display_name"] = "Qwen 4 35BA3B Abliterated-UD-IQ4XS"
cfg["aliases"] = ["Qwen 4 35BA3B Abliterated-UD-IQ4XS"]
if "vision" in cfg:
    cfg["vision"]["mmproj"] = r"I:\Strata-data\models\Qwen4-35B-A3B-IQ4_XS\mmproj-BF16.gguf"
json.dump(cfg, open(p, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
print("ok", cfg["model_name"], cfg.get("display_name"), cfg["vision"]["mmproj"])
