"""Single-purpose loopback-only test console. No shell or commands are executed."""
import logging
import socket
import threading
import paramiko

logging.getLogger("paramiko").setLevel(logging.CRITICAL)
key = paramiko.RSAKey.generate(2048)
class Server(paramiko.ServerInterface):
    def get_allowed_auths(self, username):
        return "password"
    def check_auth_password(self, username, password):
        if username == "fixture" and password == "fixture-only":
            return paramiko.AUTH_SUCCESSFUL
        return paramiko.AUTH_FAILED
    def check_channel_request(self, kind, chanid):
        return paramiko.OPEN_SUCCEEDED if kind == "session" else paramiko.OPEN_FAILED_ADMINISTRATIVELY_PROHIBITED
    def check_channel_pty_request(self, *args):
        return True
    def check_channel_shell_request(self, channel):
        return True

def run(sock):
    t = paramiko.Transport(sock)
    try:
        t.add_server_key(key)
        t.start_server(server=Server())
        channel = t.accept(10)
        if not channel:
            return
        channel.settimeout(40)
        channel.sendall(b"LAB#")
        count = 0
        line = b""
        while True:
            byte = channel.recv(1)
            if not byte or len(line)>200:
                return
            if byte != b"\r":
                line += byte
                continue
            if line == b"ping 203.0.113.8 repeat 1 timeout 1":
                result = "!\r\nSuccess rate is 100 percent (1/1), round-trip min/avg/max = 8/8/8 ms"
            elif line == b"traceroute 203.0.113.8 numeric timeout 1 probe 1":
                count += 1
                hop = ["192.0.2.2 4 msec","*", "192.0.2.3 35 msec","192.0.2.2 3 msec"][(count-1)%4]
                result = f"Tracing the route to 203.0.113.8\r\n 1 192.0.2.1 1 msec\r\n 2 {hop}\r\n 3 203.0.113.8 12 msec"
            else:
                result = "% Invalid input"
            channel.sendall(line+b"\r\n"+result.encode()+b"\r\nLAB#")
            line = b""
    except (EOFError, OSError, paramiko.SSHException):
        pass
    finally:
        t.close()

with socket.socket() as server:
    server.bind(("127.0.0.1", 0))
    server.listen(8)
    print(server.getsockname()[1], flush=True)
    while True:
        threading.Thread(target=run, args=(server.accept()[0],), daemon=True).start()
