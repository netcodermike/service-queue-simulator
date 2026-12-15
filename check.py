from pathlib import Path
import json
import subprocess
import sys
import tempfile

root = Path(__file__).resolve().parent
spec = json.loads((root / "check.json").read_text(encoding="utf-8"))
command = [sys.executable if item == "{python}" else item for item in spec["command"]]


def run(path):
    return subprocess.run([*command, str(path)], cwd=root, capture_output=True, text=True)


def assert_report(result, expected):
    assert result.returncode == 0, result.stderr
    report = json.loads(result.stdout)
    for key, value in expected.items():
        assert report[key] == value, report


assert_report(run("sample.json"), spec["expected"])
invalid = run("check.json")
assert invalid.returncode == 2 and invalid.stderr, "Malformed input was accepted"
with tempfile.TemporaryDirectory() as directory:
    path = Path(directory) / "input.json"
    for case in spec["cases"]:
        path.write_text(json.dumps(case["input"]), encoding="utf-8")
        result = run(path)
        if "error" in case:
            assert result.returncode == 2 and case["error"] in result.stderr, result
        else:
            assert_report(result, case["expected"])

print("Sample, invalid input, and regression checks passed.")
