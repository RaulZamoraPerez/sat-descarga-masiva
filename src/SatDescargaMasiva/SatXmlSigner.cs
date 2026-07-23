using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Security.Cryptography.Xml;
using System.Xml;

namespace SatDescargaMasiva;

internal static class SatXmlSigner
{
    private class SatSignedXml : SignedXml
    {
        public SatSignedXml(XmlDocument xml) : base(xml) { }
        public override XmlElement? GetIdElement(XmlDocument? doc, string id)
        {
            if (doc == null) return null;
            var elem = base.GetIdElement(doc, id);
            if (elem != null) return elem;
            var nodeList = doc.SelectNodes("//*[@*[local-name()='Id' and .='" + id + "']]");
            return nodeList?.Count > 0 ? (XmlElement)nodeList[0]! : null;
        }
    }

    public static void SignAuthRequest(XmlDocument xmlDoc, X509Certificate2 cert, string tokenUuid)
    {
        var privateKey = cert.GetRSAPrivateKey() ?? throw new CryptographicException("El certificado no contiene una clave privada RSA válida.");
        var signedXml = new SatSignedXml(xmlDoc) { SigningKey = privateKey };
        signedXml.SignedInfo!.CanonicalizationMethod = "http://www.w3.org/2001/10/xml-exc-c14n#";
        signedXml.SignedInfo!.SignatureMethod = "http://www.w3.org/2000/09/xmldsig#rsa-sha1";

        var reference = new Reference("#_0");
        reference.AddTransform(new XmlDsigExcC14NTransform());
        reference.DigestMethod = "http://www.w3.org/2000/09/xmldsig#sha1";
        signedXml.AddReference(reference);

        var keyInfo = new KeyInfo();
        var nsSecurity = "http://docs.oasis-open.org/wss/2004/01/oasis-200401-wss-wssecurity-secext-1.0.xsd";
        var securityTokenReference = xmlDoc.CreateElement("o", "SecurityTokenReference", nsSecurity);
        var referenceNode = xmlDoc.CreateElement("o", "Reference", nsSecurity);
        referenceNode.SetAttribute("ValueType", "http://docs.oasis-open.org/wss/2004/01/oasis-200401-wss-x509-token-profile-1.0#X509v3");
        referenceNode.SetAttribute("URI", "#" + tokenUuid);
        securityTokenReference.AppendChild(referenceNode);
        keyInfo.AddClause(new KeyInfoNode(securityTokenReference));
        signedXml.KeyInfo = keyInfo;

        signedXml.ComputeSignature();
        xmlDoc.GetElementsByTagName("o:Security")[0]?.AppendChild(xmlDoc.ImportNode(signedXml.GetXml(), true));
    }

    public static void SignRequest(XmlDocument xmlDoc, X509Certificate2 cert, string targetTagName)
    {
        var privateKey = cert.GetRSAPrivateKey() ?? throw new CryptographicException("El certificado no contiene una clave privada RSA válida.");
        var signedXml = new SatSignedXml(xmlDoc) { SigningKey = privateKey };
        signedXml.SignedInfo!.CanonicalizationMethod = "http://www.w3.org/TR/2001/REC-xml-c14n-20010315";
        signedXml.SignedInfo!.SignatureMethod = "http://www.w3.org/2000/09/xmldsig#rsa-sha1";

        var reference = new Reference("");
        reference.AddTransform(new XmlDsigEnvelopedSignatureTransform());
        reference.DigestMethod = "http://www.w3.org/2000/09/xmldsig#sha1";
        signedXml.AddReference(reference);

        var keyInfo = new KeyInfo();
        var x509Data = new KeyInfoX509Data();
        var serialDec = System.Numerics.BigInteger.Parse(cert.SerialNumber, System.Globalization.NumberStyles.HexNumber).ToString();
        x509Data.AddIssuerSerial(cert.Issuer, serialDec);
        x509Data.AddCertificate(cert);
        keyInfo.AddClause(x509Data);
        signedXml.KeyInfo = keyInfo;

        signedXml.ComputeSignature();
        xmlDoc.GetElementsByTagName(targetTagName)[0]?.AppendChild(xmlDoc.ImportNode(signedXml.GetXml(), true));
    }
}
