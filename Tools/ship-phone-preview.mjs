// Serve the backend's development client on one LAN interface for phone tests.
import http from 'node:http';
import net from 'node:net';

const [host, portArg = '8082'] = process.argv.slice(2);
const port = Number(portArg);
if (!host || !net.isIPv4(host) || host === '0.0.0.0' || !Number.isInteger(port) || port < 1024 || port > 65535) {
  console.error('Usage: node Tools/ship-phone-preview.mjs <LAN IPv4> [port=8082]');
  process.exit(1);
}

const backend = { hostname: '127.0.0.1', port: 8081 };
const server = http.createServer(async (request, response) => {
  if (request.method !== 'GET' || !['/dev-client', '/dev-info'].includes(request.url)) {
    response.writeHead(404).end();
    return;
  }
  try {
    const upstream = await fetch('http://127.0.0.1:8081' + request.url, { signal: AbortSignal.timeout(5000) });
    let body = await upstream.text();
    if (upstream.ok && request.url === '/dev-client' && body.includes('crypto.randomUUID()')) {
      // Request IDs correlate messages on one socket. A page-local counter is sufficient.
      body = body.replace('function command(', 'let lanRequestSequence = 0;\nfunction command(')
        .replace('crypto.randomUUID()', 'String(++lanRequestSequence)');
    }
    response.writeHead(upstream.status, {
      'Content-Type': upstream.headers.get('content-type') ?? 'text/plain; charset=utf-8',
      'Cache-Control': 'no-store'
    }).end(body);
  } catch {
    response.writeHead(502, { 'Content-Type': 'text/plain; charset=utf-8' })
      .end('Pornește backendul de dezvoltare pe 127.0.0.1:8081.');
  }
});

server.on('upgrade', (request, client, clientHead) => {
  if (request.url !== '/ws' || request.headers.upgrade?.toLowerCase() !== 'websocket' ||
      request.headers.origin !== 'http://' + request.headers.host) {
    client.end('HTTP/1.1 403 Forbidden\r\nConnection: close\r\n\r\n');
    return;
  }
  const upstream = http.request({ ...backend, path: '/ws', headers: request.headers });
  client.on('error', () => upstream.destroy());
  client.on('close', () => upstream.destroy());
  upstream.on('error', () => client.destroy());
  upstream.on('response', response => {
    response.resume();
    client.end('HTTP/1.1 502 Bad Gateway\r\nConnection: close\r\n\r\n');
  });
  upstream.on('upgrade', (response, backendSocket, backendHead) => {
    const headers = response.rawHeaders;
    let handshake = 'HTTP/1.1 101 Switching Protocols\r\n';
    for (let i = 0; i < headers.length; i += 2) handshake += headers[i] + ': ' + headers[i + 1] + '\r\n';
    client.write(handshake + '\r\n');
    if (backendHead.length) client.write(backendHead);
    if (clientHead.length) backendSocket.write(clientHead);
    backendSocket.on('error', () => client.destroy());
    backendSocket.on('close', () => client.destroy());
    client.on('close', () => backendSocket.destroy());
    client.pipe(backendSocket).pipe(client);
  });
  upstream.end();
});

server.listen(port, host, () => console.log('Phone preview: http://' + host + ':' + port + '/dev-client'));
