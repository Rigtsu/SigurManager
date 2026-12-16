using Microsoft.Extensions.Configuration;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Security.Cryptography;
using System.Text;

namespace SigurManager.Services
{
    public class WindowsCredentialStore
    {
        private const uint Generic = 1;
        private const uint PersistLocalMachine = 2;
        private const int NotFound = 1168;
        private readonly string _target;

        public WindowsCredentialStore(IConfiguration configuration)
        {
            string baseUrl = configuration["ApiSettings:BaseUrl"] ?? string.Empty;
            string hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(baseUrl.TrimEnd('/'))));
            _target = $"SigurManager:{hash}";
        }

        internal (string Username, string Password)? Read()
        {
            if (!CredRead(_target, Generic, 0, out IntPtr pointer))
            {
                int error = Marshal.GetLastWin32Error();
                if (error == NotFound)
                    return null;
                throw new Win32Exception(error);
            }

            try
            {
                Credential credential = Marshal.PtrToStructure<Credential>(pointer);
                string password = credential.CredentialBlob == IntPtr.Zero
                    ? string.Empty
                    : Marshal.PtrToStringUni(credential.CredentialBlob, checked((int)credential.CredentialBlobSize / 2)) ?? string.Empty;
                return (credential.UserName ?? string.Empty, password);
            }
            finally
            {
                CredFree(pointer);
            }
        }

        internal void Write(string username, string password)
        {
            IntPtr blob = Marshal.StringToCoTaskMemUni(password);
            try
            {
                Credential credential = new()
                {
                    Type = Generic,
                    TargetName = _target,
                    UserName = username,
                    CredentialBlob = blob,
                    CredentialBlobSize = checked((uint)(password.Length * 2)),
                    Persist = PersistLocalMachine
                };

                if (!CredWrite(ref credential, 0))
                    throw new Win32Exception(Marshal.GetLastWin32Error());
            }
            finally
            {
                Marshal.ZeroFreeCoTaskMemUnicode(blob);
            }
        }

        internal void Delete()
        {
            if (!CredDelete(_target, Generic, 0))
            {
                int error = Marshal.GetLastWin32Error();
                if (error != NotFound)
                    throw new Win32Exception(error);
            }
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct Credential
        {
            public uint Flags;
            public uint Type;
            [MarshalAs(UnmanagedType.LPWStr)] public string? TargetName;
            [MarshalAs(UnmanagedType.LPWStr)] public string? Comment;
            public FILETIME LastWritten;
            public uint CredentialBlobSize;
            public IntPtr CredentialBlob;
            public uint Persist;
            public uint AttributeCount;
            public IntPtr Attributes;
            [MarshalAs(UnmanagedType.LPWStr)] public string? TargetAlias;
            [MarshalAs(UnmanagedType.LPWStr)] public string? UserName;
        }

        [DllImport("advapi32.dll", EntryPoint = "CredReadW", CharSet = CharSet.Unicode, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool CredRead(string target, uint type, uint flags, out IntPtr credential);

        [DllImport("advapi32.dll", EntryPoint = "CredWriteW", CharSet = CharSet.Unicode, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool CredWrite(ref Credential credential, uint flags);

        [DllImport("advapi32.dll", EntryPoint = "CredDeleteW", CharSet = CharSet.Unicode, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool CredDelete(string target, uint type, uint flags);

        [DllImport("advapi32.dll")]
        private static extern void CredFree(IntPtr buffer);
    }
}
