"""Watchkeeper Archive service. Run behind an HTTPS reverse proxy for shared access."""
import argparse
import base64
import hmac
import json
import os
import re
import secrets
import sqlite3
import uuid
from contextlib import contextmanager
from contextlib import contextmanager
from datetime import datetime, timezone
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path
from urllib.parse import quote, unquote, urlsplit

MIME = {".txt": "text/plain; charset=utf-8", ".md": "text/plain; charset=utf-8",
        ".pdf": "application/pdf", ".png": "image/png", ".jpg": "image/jpeg",
        ".jpeg": "image/jpeg", ".webp": "image/webp", ".mp4": "video/mp4", ".webm": "video/webm"}
MAX_BYTES = 64 * 1024 * 1024
MANUAL = """第一封印维护手册

1. 固定外环锚点，隔绝裂隙回流。
2. 接续内环符文，恢复封锁回路。
3. 接合圣堂核心。守望者须掩护修复台，直到封印合拢。
""".encode()


class Archive:
    def __init__(self, directory, origin, password):
        self.directory = directory
        directory.mkdir(parents=True, exist_ok=True)
        self.database = directory / "catalog.sqlite3"
        self.origin = origin
        self.host = urlsplit(origin).netloc.lower()
        self.password = password
        if password:
            self.authorization = "Basic " + base64.b64encode(("keeper:" + password).encode()).decode()
        with self.connect() as db:
            db.execute("""CREATE TABLE IF NOT EXISTS files
                (id TEXT PRIMARY KEY, name TEXT NOT NULL, mime TEXT NOT NULL,
                 size INTEGER NOT NULL, created TEXT NOT NULL)""")

    @contextmanager
    def connect(self):
        db = sqlite3.connect(self.database)
        db.row_factory = sqlite3.Row
        try:
            with db:
                yield db
        finally:
            db.close()

    def list_files(self):
        with self.connect() as db:
            rows = [dict(row) for row in db.execute("SELECT * FROM files ORDER BY created DESC, id DESC")]
        return [{"id": "manual", "name": "第一封印维护手册.txt", "mime": MIME[".txt"],
                 "size": len(MANUAL), "created": None}, *rows]

    def save(self, source, name, length):
        identity = uuid.uuid4().hex
        destination = self.directory / identity
        mime = MIME[Path(name).suffix.lower()]
        created = datetime.now(timezone.utc).isoformat(timespec="seconds")
        try:
            with destination.open("xb") as output:
                remaining = length
                while remaining:
                    chunk = source.read(min(remaining, 65536))
                    if not chunk:
                        raise ValueError("文件传输提前结束。")
                    output.write(chunk)
                    remaining -= len(chunk)
            with self.connect() as db:
                db.execute("INSERT INTO files VALUES (?, ?, ?, ?, ?)", (identity, name, mime, length, created))
        except Exception:
            destination.unlink(missing_ok=True)
            raise
        return {"id": identity, "name": name, "mime": mime, "size": length, "created": created}

    def lookup(self, identity):
        with self.connect() as db:
            return db.execute("SELECT * FROM files WHERE id=?", (identity,)).fetchone()


class Handler(BaseHTTPRequestHandler):
    @property
    def store(self):
        return self.server.archive

    def setup(self):
        super().setup()
        self.connection.settimeout(20)

    def reply(self, status, mime, content, headers=None):
        self.send_response(status)
        self.send_header("Content-Type", mime)
        self.send_header("Content-Length", str(len(content)))
        self.send_header("X-Content-Type-Options", "nosniff")
        self.send_header("Cache-Control", "no-store")
        for name, value in (headers or {}).items():
            self.send_header(name, value)
        self.end_headers()
        self.wfile.write(content)

    def json(self, status, value):
        self.reply(status, "application/json; charset=utf-8", json.dumps(value, ensure_ascii=False).encode())

    def allowed(self):
        if self.headers.get("Host", "").lower() != self.store.host:
            self.json(400, {"error": "地址与档案服务配置不匹配。"})
            return False
        if self.store.password and not hmac.compare_digest(
                self.headers.get("Authorization", "").encode(), self.store.authorization.encode()):
            self.reply(401, "text/plain; charset=utf-8", "请使用馆员账号登录。".encode(),
                       {"WWW-Authenticate": 'Basic realm="Watchkeeper Archive", charset="UTF-8"'})
            return False
        return True

    def do_GET(self):
        if not self.allowed():
            return
        url = urlsplit(self.path)
        if url.path == "/":
            nonce = secrets.token_urlsafe(20)
            page = Path(__file__).with_name("archive.html").read_text(encoding="utf-8")
            csp = (f"default-src 'none'; script-src 'nonce-{nonce}'; style-src 'nonce-{nonce}'; "
                   "connect-src 'self'; frame-src 'self'; img-src 'self'; media-src 'self'; "
                   "base-uri 'none'; frame-ancestors 'none'; form-action 'none'")
            self.reply(200, "text/html; charset=utf-8", page.replace("{{NONCE}}", nonce).encode(),
                       {"Content-Security-Policy": csp, "Referrer-Policy": "no-referrer"})
        elif url.path == "/api/files":
            self.json(200, self.store.list_files())
        elif url.path == "/files/manual":
            self.reply(200, MIME[".txt"], MANUAL, {"Content-Disposition": self.disposition("第一封印维护手册.txt", url.query)})
        elif match := re.fullmatch(r"/files/([0-9a-f]{32})", url.path):
            self.file(match[1], url.query)
        else:
            self.json(404, {"error": "档案不存在。"})

    def do_POST(self):
        if not self.allowed():
            return
        if urlsplit(self.path).path != "/api/files":
            self.json(404, {"error": "入口不存在。"})
            return
        if self.headers.get("Origin") != self.store.origin:
            self.json(403, {"error": "请从档案馆网页上传。"})
            return
        name = unquote(self.headers.get("X-Filename", ""), errors="replace")
        if (not name or len(name) > 180 or re.search(r"[/\\:\x00-\x1f\x7f]", name)
                or Path(name).suffix.lower() not in MIME):
            self.json(400, {"error": "支持 TXT、Markdown、PDF、PNG、JPEG、WebP、MP4、WebM。"})
            return
        size = self.headers.get("Content-Length", "")
        if not re.fullmatch(r"[0-9]{1,10}", size) or not 0 < int(size) <= MAX_BYTES:
            self.json(413, {"error": "请选择 1 字节至 64 MiB 的文件。"})
            return
        try:
            row = self.store.save(self.rfile, name, int(size))
        except (OSError, ValueError, sqlite3.Error) as error:
            self.log_error("archive save failed: %s", error)
            self.json(500, {"error": "保存失败，请重试。"})
            return
        self.json(201, row)

    @staticmethod
    def disposition(name, query):
        mode = "attachment" if query == "download=1" else "inline"
        return f"{mode}; filename*=UTF-8''{quote(name)}"

    def file(self, identity, query):
        row = self.store.lookup(identity)
        path = self.store.directory / identity
        if not row or not path.is_file():
            self.json(404, {"error": "档案不存在。"})
            return
        size = row["size"]
        start, end = 0, size - 1
        partial = self.headers.get("Range")
        if partial:
            match = re.fullmatch(r"bytes=([0-9]{0,18})-([0-9]{0,18})", partial)
            if match and match[1]:
                start = int(match[1])
                end = min(end, int(match[2])) if match[2] else end
            elif match and match[2] and int(match[2]) > 0:
                start = max(0, size - int(match[2]))
            else:
                start = size
            if start >= size or end < start:
                self.reply(416, row["mime"], b"", {"Content-Range": f"bytes */{size}"})
                return
        self.send_response(206 if partial else 200)
        self.send_header("Content-Type", row["mime"])
        self.send_header("Content-Length", str(end - start + 1))
        self.send_header("Content-Disposition", self.disposition(row["name"], query))
        self.send_header("X-Content-Type-Options", "nosniff")
        self.send_header("Content-Security-Policy", "default-src 'none'; sandbox")
        self.send_header("Cache-Control", "private, no-store")
        self.send_header("Accept-Ranges", "bytes")
        if partial:
            self.send_header("Content-Range", f"bytes {start}-{end}/{size}")
        self.end_headers()
        with path.open("rb") as source:
            source.seek(start)
            remaining = end - start + 1
            while remaining:
                chunk = source.read(min(remaining, 65536))
                if not chunk:
                    break
                self.wfile.write(chunk)
                remaining -= len(chunk)


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--port", type=int, default=8765)
    parser.add_argument("--data", type=Path, default=Path(os.environ.get("LOCALAPPDATA", Path.home()))
                        / "Riftwatch" / "SharedArchive")
    options = parser.parse_args()
    origin = os.environ.get("RIFTWATCH_ARCHIVE_PUBLIC_ORIGIN", f"http://127.0.0.1:{options.port}").rstrip("/")
    password = os.environ.get("RIFTWATCH_ARCHIVE_PASSWORD")
    parsed = urlsplit(origin)
    if (not parsed.hostname or parsed.username or parsed.path or parsed.query or parsed.fragment
            or (origin != f"http://127.0.0.1:{options.port}" and (parsed.scheme != "https" or not password))):
        parser.error("Use the default loopback URL or configure an HTTPS origin and a keeper password.")
    with ThreadingHTTPServer(("127.0.0.1", options.port), Handler) as server:
        server.archive = Archive(options.data, origin, password)
        print(f"Watchkeeper Archive: {origin}", flush=True)
        server.serve_forever()


if __name__ == "__main__":
    main()

