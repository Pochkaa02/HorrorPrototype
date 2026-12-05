#!/usr/bin/env python3
"""Small, repeatable quality commands. Does not create commits or publish anything."""
import argparse
import json
import os
import re
from pathlib import Path
import shutil
import subprocess
import sys
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parents[1]
REPORTS = ROOT / "QA" / "Reports"


def unity(arguments, log_name, silent=False):
    editor = os.environ.get("UNITY_EDITOR") or shutil.which("Unity")
    if not editor:
        editor = str(Path.home() / "Unity/Hub/Editor/6000.3.28f1/Editor/Unity")
    if not Path(editor).is_file():
        raise RuntimeError("Set UNITY_EDITOR to the Unity executable.")
    REPORTS.mkdir(parents=True, exist_ok=True)
    graphics = [] if os.name == "nt" else ["-force-glcore"]
    audio = ["-noaudio"] if silent else []
    command = [editor, "-batchmode"] + audio + graphics + ["-projectPath", str(ROOT),
               "-logFile", str(REPORTS / log_name)] + arguments
    print("Running Unity:", log_name, flush=True)
    result = subprocess.run(command, cwd=ROOT)
    log = (REPORTS / log_name).read_text(errors="replace")
    # A compiler/analyzer failure must not be hidden behind a misleading exit code.
    errors = [line for line in log.splitlines()
              if "error CS" in line or "error UNT" in line or "Shader error" in line or "warning CS8032" in line or "warning CS9057" in line]
    warnings = sorted(set(line for line in log.splitlines() if "warning UNT" in line))
    (REPORTS / (log_name + ".analysis.json")).write_text(json.dumps({
        "compiler_or_analyzer_errors": errors, "unity_analyzer_warnings": warnings
    }, indent=2))
    if result.returncode or errors:
        raise RuntimeError(f"Unity check failed ({result.returncode}). See {REPORTS / log_name}")


def tests():
    coverage = REPORTS / "Coverage"
    if coverage.exists():
        shutil.rmtree(coverage)  # Only this command's generated coverage, never game saves.
    for platform in ("EditMode", "PlayMode"):
        unity(["-runTests", "-testPlatform", platform, "-assemblyNames", "MotherHouse." + platform + "Tests",
               "-testResults", str(REPORTS / (platform.lower() + ".xml")),
               "-debugCodeOptimization", "-enableCodeCoverage", "-coverageResultsPath", str(coverage),
               "-coverageOptions", "generateHtmlReport;generateAdditionalMetrics;assemblyFilters:+MotherHouse.Runtime"],
              platform.lower() + ".log", silent=True)
        result = ET.parse(REPORTS / (platform.lower() + ".xml")).getroot()
        if any(int(result.get(key, "0")) for key in ("failed", "inconclusive", "skipped")) or int(result.get("total", "0")) == 0:
            raise RuntimeError("Failed or empty test run: " + platform)
    analyze()
    report()


def analyze():
    responses = list((ROOT / "Library/Bee/artifacts").glob("*/MotherHouse.Runtime.rsp"))
    if not responses:
        unity(["-quit"], "analysis-import.log")
        responses = list((ROOT / "Library/Bee/artifacts").glob("*/MotherHouse.Runtime.rsp"))
    if not responses:
        raise RuntimeError("Unity did not create the compiler response file.")
    response = max(responses, key=lambda path: path.stat().st_mtime)
    text = response.read_text()
    REPORTS.mkdir(parents=True, exist_ok=True)
    for flag, filename in (("out", "analyzer-canary.dll"), ("refout", "analyzer-canary-ref.dll"),
                           ("pdb", "analyzer-canary.pdb"), ("generatedfilesout", "analyzer-generated")):
        # Windows paths contain backslashes, which re.sub would interpret as escapes.
        output_flag = '-' + flag + ':"' + str(REPORTS / filename) + '"'
        text = re.sub(r"^-" + flag + r":.*$", lambda _: output_flag, text, flags=re.M)
    text += '\n"' + str(ROOT / "Tools/AnalyzerCanary.cs") + '"\n'
    text += '-errorlog:"' + str(REPORTS / "analysis.sarif") + '"\n'
    compiler_response = REPORTS / "analyzer-canary.rsp"
    compiler_response.write_text(text)
    editor = Path(os.environ.get("UNITY_EDITOR") or str(Path.home() / "Unity/Hub/Editor/6000.3.28f1/Editor/Unity"))
    data = editor.parent / "Data"
    dotnet = "dotnet.exe" if os.name == "nt" else "dotnet"
    command = [str(data / "NetCoreRuntime" / dotnet), str(data / "DotNetSdkRoslyn/csc.dll"), "@" + str(compiler_response)]
    process = subprocess.run(command, cwd=ROOT, text=True, stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
    (REPORTS / "analysis.log").write_text(process.stdout)
    detected = "error UNT0006" in process.stdout
    other_errors = [line for line in process.stdout.splitlines() if "error " in line and "error UNT0006" not in line]
    (REPORTS / "analysis.json").write_text(json.dumps({
        "analyzer": "Microsoft.Unity.Analyzers 1.28.0", "canary_detected": detected,
        "other_errors": other_errors, "report": "analysis.sarif"
    }, indent=2))
    if not detected or other_errors:
        raise RuntimeError("Analyzer canary failed. See QA/Reports/analysis.log")
    print("Analyzer verified: incorrect Unity Update signature was rejected (UNT0006).")


def docs():
    docker = shutil.which("docker")
    if not docker:
        raise RuntimeError("Start Docker Desktop or install the Docker CLI and engine.")
    subprocess.run([docker, "build", "-t", "mother-house-docs", "-f",
                    "Documentation/Dockerfile", "Documentation"], cwd=ROOT, check=True)
    subprocess.run([docker, "run", "--rm", "--mount",
                    f"type=bind,source={ROOT},target=/project", "mother-house-docs"],
                   cwd=ROOT, check=True)
    index = ROOT / "Documentation/generated/html/index.html"
    if not index.is_file():
        raise RuntimeError("Doxygen did not generate HTML.")
    print(index)


def report():
    result = {"tests": {}, "coverage": {}, "profile": {}}
    for name in ("editmode", "playmode"):
        path = REPORTS / (name + ".xml")
        if path.exists():
            node = ET.parse(path).getroot()
            result["tests"][name] = {key: node.get(key) for key in
                                     ("total", "passed", "failed", "skipped", "duration", "end-time")}
    # Use the official Unity/ReportGenerator line metric, not an average of run percentages.
    official_summary = REPORTS / "Coverage/Report/Summary.json"
    result["coverage"] = {"available": False, "percent": None,
                          "scope": "All MotherHouse.Runtime; inactive game scripts are included."}
    if official_summary.exists():
        official = json.loads(official_summary.read_text())
        summary = official["summary"]
        result["coverage"].update({"available": True, "percent": summary["linecoverage"],
                                  "covered_lines": summary["coveredlines"],
                                  "coverable_lines": summary["coverablelines"],
                                  "method_percent": summary["methodcoverage"],
                                  "target_percent": 100,
                                  "full_coverage_reached": summary["linecoverage"] == 100,
                                  "classes": {item["name"]: item["coverage"]
                                              for assembly in official["coverage"]["assemblies"]
                                              for item in assembly["classesinassembly"]}})
    analysis = REPORTS / "analysis.json"
    if analysis.exists(): result["analysis"] = json.loads(analysis.read_text())
    profile = REPORTS / "profile.json"
    if profile.exists():
        data = json.loads(profile.read_text())
        frames = sorted(frame["frameMilliseconds"] for frame in data["frames"])
        result["profile"] = {"frames": len(frames), "editor_measurement": True,
                             "main_thread_counter_available": data["mainThreadCounterAvailable"],
                             "memory_counter_available": data["memoryCounterAvailable"],
                             "median_frame_ms": frames[len(frames) // 2] if frames else None,
                             "p95_frame_ms": frames[min(len(frames)-1, int(len(frames)*.95))] if frames else None}
    target = ROOT / "QA/quality-status.json"
    target.write_text(json.dumps(result, indent=2, ensure_ascii=False) + "\n")
    print(json.dumps({"tests": result["tests"], "coverage_percent": result["coverage"].get("percent"),
                      "profile": result["profile"]}, indent=2))


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("command", choices=("test", "docs", "report", "profile", "analyze"))
    command = parser.parse_args().command
    if command == "test": tests()
    elif command == "docs": docs()
    elif command == "analyze": analyze()
    elif command == "profile": unity(["-executeMethod", "EpisodeProfileCheck.Run"], "profile.log"); report()
    else: report()


if __name__ == "__main__":
    try:
        main()
    except (RuntimeError, subprocess.CalledProcessError) as error:
        print(str(error), file=sys.stderr)
        sys.exit(1)
