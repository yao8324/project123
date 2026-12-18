using System;
using System.Runtime.InteropServices;
using System.Text;

namespace ArcaneArchive.Core
{
    internal static class LegacyLibraryPreferences
    {
        // Read the previous product's native preference store only when the new product has no value.
        // The old store is never modified.
        public static bool TryGetInt(string key, out int result)
        {
            result = 0;
            try
            {
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
                return TryReadWindows(key, out result);
#elif UNITY_EDITOR_OSX || UNITY_STANDALONE_OSX
                IntPtr domain = CFStringCreateWithCString(IntPtr.Zero, "unity.DefaultCompany.Riftwatch", 0x08000100);
                IntPtr name = CFStringCreateWithCString(IntPtr.Zero, key, 0x08000100);
                IntPtr value = IntPtr.Zero;
                try
                {
                    if (domain == IntPtr.Zero || name == IntPtr.Zero) return false;
                    value = CFPreferencesCopyAppValue(name, domain);
                    if (value == IntPtr.Zero || CFGetTypeID(value) != CFNumberGetTypeID()) return false;
                    return CFNumberGetValue(value, 3, out result);
                }
                finally
                {
                    if (value != IntPtr.Zero) CFRelease(value);
                    if (name != IntPtr.Zero) CFRelease(name);
                    if (domain != IntPtr.Zero) CFRelease(domain);
                }
#endif
            }
            catch (Exception)
            {
                // An unavailable legacy platform store cannot prevent the current game from starting.
            }
            return false;
        }

#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
        // Unity's .NET Standard player does not reference Microsoft.Win32.Registry.
        // Query the original keys with read access only, preserving legacy values as stored.
        private static bool TryReadWindows(string key, out int result)
        {
            result = 0;
            var currentUser = new IntPtr(unchecked((int)0x80000001));
            const uint queryValue = 0x0001;
            if (RegOpenKeyExW(currentUser, @"Software\DefaultCompany\Riftwatch", 0, queryValue, out var handle) != 0)
                return false;
            try
            {
                for (uint index = 0; ; index++)
                {
                    var storedKey = new StringBuilder(16384);
                    uint length = (uint)storedKey.Capacity;
                    int status = RegEnumValueW(handle, index, storedKey, ref length, IntPtr.Zero, out uint type, IntPtr.Zero, out uint dataLength);
                    if (status == 259) break; // ERROR_NO_MORE_ITEMS
                    if (status != 0) return false;
                    if (type != 4 || dataLength != 4) continue; // REG_DWORD
                    string name = storedKey.ToString();
                    if (name != key && !name.StartsWith(key + "_h", StringComparison.Ordinal)) continue;
                    if (RegQueryValueExW(handle, name, IntPtr.Zero, out type, out result, ref dataLength) == 0 && type == 4) return true;
                }
                return false;
            }
            finally { RegCloseKey(handle); }
        }
        [DllImport("advapi32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        private static extern int RegOpenKeyExW(IntPtr root, string subkey, uint options, uint access, out IntPtr handle);
        [DllImport("advapi32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        private static extern int RegEnumValueW(IntPtr handle, uint index, StringBuilder name, ref uint nameLength, IntPtr reserved, out uint type, IntPtr data, out uint dataLength);
        [DllImport("advapi32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        private static extern int RegQueryValueExW(IntPtr handle, string name, IntPtr reserved, out uint type, out int value, ref uint dataLength);
        [DllImport("advapi32.dll", ExactSpelling = true)] private static extern int RegCloseKey(IntPtr handle);
#endif

#if UNITY_EDITOR_OSX || UNITY_STANDALONE_OSX
        private const string CoreFoundation = "/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation";
        [DllImport(CoreFoundation)] private static extern IntPtr CFStringCreateWithCString(IntPtr allocator, string value, uint encoding);
        [DllImport(CoreFoundation)] private static extern IntPtr CFPreferencesCopyAppValue(IntPtr key, IntPtr applicationID);
        [DllImport(CoreFoundation)] private static extern ulong CFGetTypeID(IntPtr value);
        [DllImport(CoreFoundation)] private static extern ulong CFNumberGetTypeID();
        [DllImport(CoreFoundation)] [return: MarshalAs(UnmanagedType.I1)] private static extern bool CFNumberGetValue(IntPtr value, int type, out int result);
        [DllImport(CoreFoundation)] private static extern void CFRelease(IntPtr value);
#endif
    }
}
