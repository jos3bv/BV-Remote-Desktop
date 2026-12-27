// Loopback-only JVM adapter for the unmodified Moonlight Android PairingManager.
// No Android device, real PC profile or reusable client credentials are involved.
package com.limelight.nvstream.http;

import java.io.*;
import java.net.*;
import java.nio.charset.StandardCharsets;
import java.security.*;
import java.security.cert.X509Certificate;
import java.util.Base64;
import javax.net.ssl.*;
import javax.xml.parsers.DocumentBuilderFactory;

public final class NvHTTP implements LimelightCryptoProvider {
    private static final char[] PASSWORD = "temporary".toCharArray();
    private final KeyStore keys;
    private X509Certificate server;
    private final String id = Long.toHexString(new SecureRandom().nextLong());

    NvHTTP() throws Exception {
        keys = KeyStore.getInstance(new File("work/client.p12"), PASSWORD);
    }

    public static void main(String[] args) throws Exception {
        var transport = new NvHTTP();
        var manager = new PairingManager(transport, transport);
        String info = transport.get("serverinfo", "", false);
        String code = PairingManager.generatePinString();
        // Private pipe to the test process. The code is never written to the CI log.
        System.out.println(code);
        if (manager.pair(info, code) != PairingManager.PairState.PAIRED)
            throw new AssertionError("Pairing did not complete");
        String apps = transport.get("applist", "", true);
        if (!"BV Desktop".equals(getXmlString(apps, "AppTitle", true)))
            throw new AssertionError("Desktop unavailable");
    }

    public X509Certificate getClientCertificate() {
        try { return (X509Certificate) keys.getCertificate("test"); }
        catch (Exception ex) { throw new IllegalStateException(ex); }
    }
    public PrivateKey getClientPrivateKey() {
        try { return (PrivateKey) keys.getKey("test", PASSWORD); }
        catch (Exception ex) { throw new IllegalStateException(ex); }
    }
    public String encodeBase64String(byte[] data) { return Base64.getEncoder().encodeToString(data); }
    public byte[] getPemEncodedClientCertificate() {
        try {
            String body = Base64.getMimeEncoder(64, new byte[]{10}).encodeToString(getClientCertificate().getEncoded());
            return ("-----BEGIN CERTIFICATE-----\n" + body + "\n-----END CERTIFICATE-----\n")
                .getBytes(StandardCharsets.US_ASCII);
        } catch (Exception ex) { throw new IllegalStateException(ex); }
    }
    void setServerCert(X509Certificate cert) { server = cert; }
    static String getXmlString(String xml, String tag, boolean required) throws IOException {
        try {
            var factory = DocumentBuilderFactory.newInstance();
            factory.setFeature("http://apache.org/xml/features/disallow-doctype-decl", true);
            var document = factory.newDocumentBuilder().parse(new ByteArrayInputStream(xml.getBytes(StandardCharsets.UTF_8)));
            var node = document.getElementsByTagName(tag).item(0);
            if (node == null && required) throw new IOException("Missing field " + tag);
            return node == null ? null : node.getTextContent();
        } catch (Exception ex) { throw new IOException(ex); }
    }
    int getServerMajorVersion(String xml) throws IOException {
        return Integer.parseInt(getXmlString(xml, "appversion", true).split("[.]")[0]);
    }
    String executePairingCommand(String query, boolean timeout) throws IOException {
        return get("pair", "devicename=BVTest&updateState=1&" + query, false);
    }
    String executePairingChallenge() throws IOException {
        return get("pair", "devicename=BVTest&updateState=1&phrase=pairchallenge", true);
    }
    void unpair() throws IOException { get("unpair", "", false); }

    private String get(String path, String query, boolean secure) throws IOException {
        String base = secure ? "https://127.0.0.1:47984/" : "http://127.0.0.1:47989/";
        var url = URI.create(base + path + "?uniqueid=" + id + "&" + query).toURL();
        var conn = (HttpURLConnection) url.openConnection(Proxy.NO_PROXY);
        conn.setConnectTimeout(5000);
        conn.setReadTimeout(20000);
        conn.setInstanceFollowRedirects(false);
        try {
            if (conn instanceof HttpsURLConnection https) {
                var identity = KeyManagerFactory.getInstance(KeyManagerFactory.getDefaultAlgorithm());
                identity.init(keys, PASSWORD);
                var trust = KeyStore.getInstance("PKCS12");
                trust.load(null);
                trust.setCertificateEntry("paired", server);
                var verifier = TrustManagerFactory.getInstance(TrustManagerFactory.getDefaultAlgorithm());
                verifier.init(trust);
                var tls = SSLContext.getInstance("TLS");
                tls.init(identity.getKeyManagers(), verifier.getTrustManagers(), null);
                https.setSSLSocketFactory(tls.getSocketFactory());
                https.setHostnameVerifier((name, session) -> {
                    try { return name.equals("127.0.0.1") && server.equals(session.getPeerCertificates()[0]); }
                    catch (SSLPeerUnverifiedException ex) { return false; }
                });
            }
            try (var stream = conn.getInputStream()) {
                return new String(stream.readAllBytes(), StandardCharsets.UTF_8);
            }
        } catch (GeneralSecurityException ex) { throw new IOException(ex); }
        finally { conn.disconnect(); }
    }
}
