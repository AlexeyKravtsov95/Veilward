"""Сохраняет обезличенные XML в отчёте. Выполнять после всех прогонов."""
from pathlib import Path
import gzip
import re
import subprocess
import sys
import tempfile

inputs = Path("TestResults/MAP3")
reports = Path(__file__).parent
for name in "BaseBalance Base ArchiveCheck ArchivePlay CrimsonCheck CrimsonPlay FinalArt After Cold-write Cold-read Cold-record Events2 CrimsonBase Regular Occupied EditMode PlayFirst PlaySecond PlayMode".split():
    if name in ("PlayFirst", "PlaySecond") and not (inputs / (name + ".xml")).exists():
        continue  # Промежуточные версии тестов, если они запускались.
    source = (inputs / (name + ".xml")).read_text()
    source = source.replace(str(Path.home()), "~").replace(tempfile.gettempdir(), "/tmp")
    source = re.sub(r"/(?:private/)?var/folders/[^/]+/[^/]+/T/", "/tmp/", source)
    source = re.sub(r'(<environment [^>]*?user=")[^"]*"', r'\1local"', source)
    target = reports / (name + ".xml.gz")
    target.write_bytes(gzip.compress(source.encode(), mtime=0))
    with tempfile.NamedTemporaryFile(suffix=".xml") as report:
        report.write(gzip.decompress(target.read_bytes()))
        report.flush()
        subprocess.run([sys.executable, "-B", "Scripts/verify_unity_test_results.py", report.name], check=True)
