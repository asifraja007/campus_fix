"""Run from the project root after 'dotnet build -c Release'. Requires Python 3."""
import csv
import http.cookiejar
import io
import os
import re
import socket
import subprocess
import tempfile
import time
import urllib.error
import urllib.parse
import urllib.request
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
DLL = ROOT / "bin/Release/net10.0/CampusFix.dll"
TOKEN = re.compile(r'name="__RequestVerificationToken"[^>]+value="([^"]+)"')

class Session:
    def __init__(self, base):
        self.base = base
        self.http = urllib.request.build_opener(urllib.request.HTTPCookieProcessor(http.cookiejar.CookieJar()))

    def request(self, path, fields=None):
        body = None if fields is None else urllib.parse.urlencode(fields).encode()
        with self.http.open(self.base + path, body, timeout=8) as response:
            return response.geturl(), response.read().decode("utf-8-sig")

    def submit(self, page, target, **fields):
        _, html = self.request(page)
        token = TOKEN.search(html)
        assert token, "Missing anti-forgery token on " + page
        return self.request(target, dict(fields, __RequestVerificationToken=token.group(1)))

def workflow(base):
    student, admin, visitor = (Session(base) for _ in range(3))
    registration = dict(FullName="Workflow Student", Email="workflow@example.test",
                        Password="Workflow@123", ConfirmPassword="Workflow@123")
    _, page = student.submit("/Account/Register", "/Account/Register", **registration)
    assert "My overview" in page
    _, page = student.submit("/Account/Profile", "/Account/Profile", FullName="Workflow Reporter", Phone="9876543210")
    assert "Workflow Reporter" in page
    url, page = student.submit("/Tickets/Create", "/Tickets/Create", Title="Workflow projector test",
                               Location="Test room", Description="Projector loses signal during lectures.",
                               CategoryId=1, Priority="High")
    detail = urllib.parse.urlsplit(url).path
    assert detail.startswith("/Tickets/Details/") and "Complaint submitted." in page
    ticket = detail.split("/")[-1]
    url, _ = visitor.request(detail)
    assert "/Account/Login" in url
    visitor.submit("/Account/Login", "/Account/Login", Email="student@campusfix.test", Password="CampusStudent@123")
    try:
        visitor.request(detail)
    except urllib.error.HTTPError as e:
        assert e.code == 404
    else:
        raise AssertionError("Another student could view the complaint")
    _, admin_page = admin.submit("/Account/Login", "/Account/Login", Email="admin@campusfix.test", Password="CampusAdmin@123")
    assert "Campus overview" in admin_page
    for path in ("/Admin/Students", "/Admin/Categories", "/Admin/Reports", "/Tickets"):
        admin.request(path)
    for revision, stage in enumerate(("Assigned","InProgress","Resolved"), start=1):
        _, page = admin.submit(detail, "/Tickets/Triage/"+ticket, status=stage, priority="High",
                               department=1, remarks="Projector cable checked.", revision=revision)
        assert "Projector cable checked." in page
    _, page = student.request(detail)
    assert "Resolved" in page and "Projector cable checked." in page
    _, raw = admin.request("/Admin/Export?Status=Resolved&Q=Workflow")
    rows = list(csv.DictReader(io.StringIO(raw)))
    assert len(rows)==1 and rows[0]["ID"]==ticket and rows[0]["Student"]=="Workflow Reporter"
    student.submit("/Account/Profile", "/Account/Logout")
    url, _ = student.request(detail)
    assert "/Account/Login" in url
    print("PASS registration, sign-in, profile, complaint submission, privacy, triage, history, export and logout")

if __name__ == "__main__":
    if not DLL.is_file():
        raise SystemExit("First run dotnet build -c Release from the project folder.")
    with socket.socket() as sock:
        sock.bind(("127.0.0.1",0))
        port=sock.getsockname()[1]
    base=f"http://127.0.0.1:{port}"
    with tempfile.TemporaryDirectory() as directory:
        env=dict(os.environ, DataDirectory=directory, DemoMode="true", ASPNETCORE_URLS=base)
        with tempfile.TemporaryFile() as log:
            app=subprocess.Popen(["dotnet",str(DLL)],cwd=ROOT,env=env,stdout=log,stderr=subprocess.STDOUT)
            try:
                for _ in range(120):
                    if app.poll() is not None:
                        log.seek(0)
                        raise RuntimeError(log.read().decode(errors="replace"))
                    try:
                        Session(base).request("/")
                        break
                    except urllib.error.URLError:
                        time.sleep(.25)
                else:
                    raise RuntimeError("CampusFix did not start in 30 seconds")
                workflow(base)
            finally:
                app.terminate()
                app.wait(timeout=15)
