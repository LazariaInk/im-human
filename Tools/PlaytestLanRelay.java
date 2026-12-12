import java.io.IOException;
import java.net.InetSocketAddress;
import java.net.ServerSocket;
import java.net.Socket;

class PlaytestLanRelay {
    public static void main(String[] args) throws IOException {
        if (args.length != 3) throw new IllegalArgumentException("Usage: PlaytestLanRelay <LAN IPv4> <public port> <backend port>");
        String address = args[0];
        int publicPort = Integer.parseInt(args[1]);
        int backendPort = Integer.parseInt(args[2]);
        try (var server = new ServerSocket()) {
            server.bind(new InetSocketAddress(address, publicPort));
            System.out.printf("Playtest LAN relay %s:%d -> %s:%d%n", address, publicPort, address, backendPort);
            while (true) {
                Socket client = server.accept();
                Thread.startVirtualThread(() -> connect(client, address, backendPort));
            }
        }
    }

    private static void connect(Socket client, String address, int port) {
        try (client; var backend = new Socket()) {
            backend.connect(new InetSocketAddress(address, port), 3000);
            client.setTcpNoDelay(true);
            backend.setTcpNoDelay(true);
            Thread upstream = Thread.startVirtualThread(() -> copy(client, backend));
            copy(backend, client);
            upstream.join();
        } catch (IOException ignored) {
            // Either endpoint may disconnect while a match client is reconnecting.
        } catch (InterruptedException interrupted) {
            Thread.currentThread().interrupt();
        }
    }

    private static void copy(Socket from, Socket to) {
        try {
            from.getInputStream().transferTo(to.getOutputStream());
            to.shutdownOutput();
        } catch (IOException ignored) {
            try { from.close(); } catch (IOException suppressed) { }
            try { to.close(); } catch (IOException suppressed) { }
        }
    }
}
