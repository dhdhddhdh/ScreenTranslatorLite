using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace ScreenTranslatorLite.Services;

public sealed class SecureKeyService
{
    private readonly string _keyFile;

    public SecureKeyService(string dataDirectory)
    {
        Directory.CreateDirectory(dataDirectory);
        _keyFile = Path.Combine(dataDirectory, "key.dat");
    }

    public void SaveApiKey(string apiKey)
    {
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            DeleteApiKey();
            return;
        }

        var bytes = Encoding.UTF8.GetBytes(apiKey.Trim());
        var encrypted = DpapiProtect(bytes);
        File.WriteAllBytes(_keyFile, encrypted);
    }

    public string? LoadApiKey()
    {
        if (!File.Exists(_keyFile))
        {
            return null;
        }

        try
        {
            var encrypted = File.ReadAllBytes(_keyFile);
            var bytes = DpapiUnprotect(encrypted);
            return Encoding.UTF8.GetString(bytes);
        }
        catch
        {
            return null;
        }
    }

    public void DeleteApiKey()
    {
        if (File.Exists(_keyFile))
        {
            File.Delete(_keyFile);
        }
    }

    private static byte[] DpapiProtect(byte[] data)
    {
        using var input = DataBlob.FromBytes(data);
        if (!CryptProtectData(input.Pointer, "ScreenTranslatorLite", IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, 0, out var output))
        {
            throw new InvalidOperationException("DPAPI 加密失败。");
        }

        return output.ToBytesAndFree();
    }

    private static byte[] DpapiUnprotect(byte[] data)
    {
        using var input = DataBlob.FromBytes(data);
        if (!CryptUnprotectData(input.Pointer, out var description, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, 0, out var output))
        {
            throw new InvalidOperationException("DPAPI 解密失败。");
        }

        if (description != IntPtr.Zero)
        {
            LocalFree(description);
        }

        return output.ToBytesAndFree();
    }

    [DllImport("crypt32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool CryptProtectData(
        IntPtr pDataIn,
        string? szDataDescr,
        IntPtr pOptionalEntropy,
        IntPtr pvReserved,
        IntPtr pPromptStruct,
        int dwFlags,
        out NativeDataBlob pDataOut);

    [DllImport("crypt32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool CryptUnprotectData(
        IntPtr pDataIn,
        out IntPtr ppszDataDescr,
        IntPtr pOptionalEntropy,
        IntPtr pvReserved,
        IntPtr pPromptStruct,
        int dwFlags,
        out NativeDataBlob pDataOut);

    [DllImport("kernel32.dll")]
    private static extern IntPtr LocalFree(IntPtr hMem);

    [StructLayout(LayoutKind.Sequential)]
    private readonly struct NativeDataBlob
    {
        private readonly int cbData;
        private readonly IntPtr pbData;

        public byte[] ToBytesAndFree()
        {
            try
            {
                var bytes = new byte[cbData];
                if (cbData > 0)
                {
                    Marshal.Copy(pbData, bytes, 0, cbData);
                }

                return bytes;
            }
            finally
            {
                if (pbData != IntPtr.Zero)
                {
                    LocalFree(pbData);
                }
            }
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private readonly struct DataBlob : IDisposable
    {
        public readonly IntPtr Pointer;

        private DataBlob(IntPtr pointer)
        {
            Pointer = pointer;
        }

        public static DataBlob FromBytes(byte[] bytes)
        {
            var blobSize = Marshal.SizeOf<NativeInputDataBlob>();
            var pointer = Marshal.AllocHGlobal(blobSize);
            var dataPointer = Marshal.AllocHGlobal(bytes.Length);
            Marshal.Copy(bytes, 0, dataPointer, bytes.Length);
            Marshal.StructureToPtr(new NativeInputDataBlob(bytes.Length, dataPointer), pointer, false);
            return new DataBlob(pointer);
        }

        public void Dispose()
        {
            if (Pointer == IntPtr.Zero)
            {
                return;
            }

            var blob = Marshal.PtrToStructure<NativeInputDataBlob>(Pointer);
            if (blob.DataPointer != IntPtr.Zero)
            {
                Marshal.FreeHGlobal(blob.DataPointer);
            }

            Marshal.FreeHGlobal(Pointer);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private readonly struct NativeInputDataBlob
    {
        public readonly int Size;
        public readonly IntPtr DataPointer;

        public NativeInputDataBlob(int size, IntPtr dataPointer)
        {
            Size = size;
            DataPointer = dataPointer;
        }
    }
}
