"""Local HTTP fixture for the native UI integration test; never contacts a model."""
import json
import pathlib
import sys
from http.server import BaseHTTPRequestHandler, HTTPServer

test_dir = pathlib.Path(sys.argv[1])
test_dir.mkdir(parents=True, exist_ok=True)

class Handler(BaseHTTPRequestHandler):
    def do_POST(self):
        request = json.loads(self.rfile.read(int(self.headers['Content-Length'])))
        (test_dir / 'request.json').write_text(json.dumps(request, ensure_ascii=False), encoding='utf-8')
        text = '锅戴稳啦，我在这里陪你。'
        data = json.dumps({'choices': [{'delta': {'content': text}}]}, ensure_ascii=False)
        body = ('data: ' + data + '\n\ndata: [DONE]\n\n').encode('utf-8')
        self.send_response(200)
        self.send_header('Content-Type', 'text/event-stream')
        self.send_header('Content-Length', str(len(body)))
        self.end_headers()
        self.wfile.write(body)
    def log_message(self, *args):
        pass

server = HTTPServer(('127.0.0.1', 0), Handler)
(test_dir / 'endpoint.txt').write_text(f'http://127.0.0.1:{server.server_port}/v1', encoding='utf-8')
server.serve_forever()
