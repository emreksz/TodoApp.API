using System.Security.Cryptography;
using System.Text;
using TodoApp.API.Controllers;

namespace TodoApp.API.Helper
{
    public static class EncryptionHelper
    {
        public static string Encrypt(string PlainText, string masterKey)
        {
            if (string.IsNullOrEmpty(PlainText))
                return string.Empty;
            using Aes aes = Aes.Create();
            aes.Key = SHA256.HashData(Encoding.UTF8.GetBytes(masterKey));
            aes.IV = new byte[16];
            using var encryptor = aes.CreateEncryptor(aes.Key, aes.IV);
            byte[] inputByte = Encoding.UTF8.GetBytes(PlainText);
            byte[] encryptedByte = encryptor.TransformFinalBlock(inputByte, 0, inputByte.Length);
            return Convert.ToBase64String(encryptedByte);

        }
    }
}