import json
import sys
import urllib.request

URL = "http://127.0.0.1:8080/mcp"


def post(payload, sid=None, timeout=180):
    data = json.dumps(payload).encode()
    req = urllib.request.Request(URL, data=data, method="POST")
    req.add_header("Content-Type", "application/json")
    req.add_header("Accept", "application/json, text/event-stream")
    if sid:
        req.add_header("mcp-session-id", sid)
    try:
        resp = urllib.request.urlopen(req, timeout=timeout)
        body = resp.read().decode("utf-8", "replace")
        return resp.headers.get("mcp-session-id"), body
    except urllib.error.HTTPError as e:
        return None, e.read().decode("utf-8", "replace")


def parse(body):
    for line in body.splitlines():
        if line.startswith("data: "):
            return json.loads(line[6:])
    if not body.strip():
        return {}
    return json.loads(body)


def main():
    code_file = sys.argv[1]
    tool = sys.argv[2] if len(sys.argv) > 2 else "execute_code"

    with open(code_file, encoding="utf-8") as f:
        code = f.read()

    sid, _ = post({
        "jsonrpc": "2.0", "id": 1, "method": "initialize",
        "params": {
            "protocolVersion": "2024-11-05",
            "capabilities": {},
            "clientInfo": {"name": "wb", "version": "1"},
        },
    })

    post({"jsonrpc": "2.0", "method": "notifications/initialized"}, sid)

    args = {"action": "execute", "code": code} if tool == "execute_code" else json.loads(code)
    _, body = post({
        "jsonrpc": "2.0", "id": 2, "method": "tools/call",
        "params": {"name": tool, "arguments": args},
    }, sid)

    result = parse(body)
    print(json.dumps(result, ensure_ascii=False, indent=1)[:6000])


if __name__ == "__main__":
    main()
