"""Verify migration contracts without starting Unity or reading local secrets."""
from pathlib import Path
import argparse
import hashlib
import json
import re


def verify(root: Path, strict_baseline: bool = False) -> dict:
    contracts = json.loads((root / "docs/refactoring/asset-contracts.json").read_text(encoding="utf-8"))
    baseline = json.loads((root / "docs/refactoring/baseline-20261117.json").read_text(encoding="utf-8"))
    moves = json.loads((root / "docs/refactoring/file-moves.json").read_text(encoding="utf-8"))["moves"]
    failures = []
    baseline_differences = []

    def destination(path):
        for _ in range(len(moves) + 1):
            updated = path
            for move in sorted(moves, key=lambda m: len(m["from"]), reverse=True):
                if path == move["from"] or path.startswith(move["from"] + "/"):
                    updated = move["to"] + path[len(move["from"]):]
                    break
            if updated == path:
                return path
            path = updated
        raise ValueError("Cyclic move map")

    for asset in contracts["assetGuids"]:
        meta = root / (destination(asset["path"]) + ".meta")
        if not meta.is_file() or not re.search(r"^guid: " + asset["guid"] + r"$", meta.read_text(encoding="utf-8-sig"), re.M):
            failures.append("GUID changed or missing: " + asset["path"])
    for path in contracts["resourcePaths"]:
        if not (root / "Assets/Resources" / path).is_file():
            failures.append("Resources path missing: " + path)

    protected = {"Assets/Scenes/SampleScene.unity", "Assets/Resources/MaplestoryBoldSDF.asset", "ProjectSettings/ProjectSettings.asset"}
    for record in baseline["preservedFiles"]:
        if record["path"] in protected:
            file = root / record["path"]
            if not file.is_file():
                failures.append("Protected user file missing: " + record["path"])
            elif hashlib.sha256(file.read_bytes()).hexdigest() != record["sha256"]:
                baseline_differences.append(record["path"])
    if strict_baseline:
        failures.extend("Protected user file changed: " + path for path in baseline_differences)

    current_docs = [root / "README.md", *list((root / "docs").rglob("*.md")), *list((root / "Tools").glob("*/README.md"))]
    checked_links = 0
    for doc in current_docs:
        relative = doc.relative_to(root).as_posix()
        if relative.startswith(("docs/archive/", "docs/testing/reports/")):
            continue  # Historical evidence may intentionally contain old absolute paths.
        for target in re.findall(r"\]\(([^)]+)\)", doc.read_text(encoding="utf-8-sig")):
            target = target.strip("<>").split("#")[0]
            if not target or ":" in target:
                continue
            checked_links += 1
            if not (doc.parent / target).exists():
                failures.append(f"Broken link: {relative} -> {target}")

    runtime = root / "Assets/Scripts"
    for source in runtime.rglob("*.cs"):
        if not Path(str(source) + ".meta").is_file():
            failures.append("Missing script metadata: " + source.relative_to(root).as_posix())
    for project in (root / "Tools/CodeOnlyChecks").glob("*.csproj"):
        for include in re.findall(r'<Compile Include="([^"]+)"', project.read_text(encoding="utf-8")):
            if "*" not in include and not (project.parent / include).is_file():
                failures.append("Broken compile include: " + include)
    return {"assetGuidContracts": len(contracts["assetGuids"]), "resourcePaths": len(contracts["resourcePaths"]),
            "protectedUserFiles": len(protected), "protectedBaselineDifferences": baseline_differences,
            "currentDocumentLinks": checked_links,
            "runtimeScripts": len(list(runtime.rglob("*.cs"))), "failures": failures,
            "scope": "filesystem/GUID/document checks only; Unity/device not executed"}


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--root", type=Path, default=Path(__file__).resolve().parents[2])
    parser.add_argument("--report", type=Path)
    parser.add_argument("--strict-baseline", action="store_true",
                        help="Treat differences from the original migration snapshot as failures.")
    args = parser.parse_args()
    report = verify(args.root.resolve(), args.strict_baseline)
    if args.report:
        args.report.parent.mkdir(parents=True, exist_ok=True)
        args.report.write_text(json.dumps(report, ensure_ascii=False, indent=2), encoding="utf-8")
    print(json.dumps(report, ensure_ascii=True))
    raise SystemExit(bool(report["failures"]))
