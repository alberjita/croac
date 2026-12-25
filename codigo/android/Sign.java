import com.android.apksig.ApkSigner;
import java.io.*;
import java.security.*;
import java.security.cert.X509Certificate;
import java.util.*;

/** Firma un APK: Sign <keystore> <clave> <entrada> <salida> */
public class Sign {
    public static void main(String[] a) throws Exception {
        KeyStore k = KeyStore.getInstance("PKCS12");
        try (InputStream i = new FileInputStream(a[0])) { k.load(i, a[1].toCharArray()); }
        String al = k.aliases().nextElement();
        ApkSigner.SignerConfig c = new ApkSigner.SignerConfig.Builder("monitor",
            (PrivateKey) k.getKey(al, a[1].toCharArray()),
            Collections.singletonList((X509Certificate) k.getCertificate(al))).build();
        new ApkSigner.Builder(Collections.singletonList(c)).setInputApk(new File(a[2])).setOutputApk(new File(a[3]))
            .setMinSdkVersion(26).build().sign();
    }
}
