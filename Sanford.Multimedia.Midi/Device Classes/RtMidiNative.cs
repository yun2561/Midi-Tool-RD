#region License

/* RtMidi P/Invoke loader — same MIT license as parent project where applicable. */

#endregion

using System;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace Sanford.Multimedia.Midi
{
    /// <summary>
    /// Optional names used to load the RtMidi C API DLL (default: rtmidi.dll, then rtmidi32.dll).
    /// Set <see cref="NativeLibraryNames"/> before opening any MIDI device.
    /// </summary>
    public static class MidiRtMidi
    {
        private static readonly object Sync = new object();
        private static string[] _names = { "rtmidi32.dll","rtmidi.dll" };

        public static string[] NativeLibraryNames
        {
            get
            {
                lock (Sync)
                {
                    return (string[])_names.Clone();
                }
            }
            set
            {
                if (value == null || value.Length == 0)
                    throw new ArgumentException("At least one library name is required.", "value");
                lock (Sync)
                {
                    if (RtMidiNative.IsLoaded)
                        throw new InvalidOperationException("Set NativeLibraryNames before any MIDI I/O.");
                    _names = (string[])value.Clone();
                }
            }
        }

        internal static string[] GetNamesSnapshot()
        {
            lock (Sync)
            {
                return (string[])_names.Clone();
            }
        }
    }

    internal static class RtMidiNative
    {
        internal static bool IsLoaded { get { return _module != IntPtr.Zero; } }

        private static IntPtr _module;
        private static readonly object LoadLock = new object();

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate IntPtr DInCreateDefault();

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate void DInFree(IntPtr device);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate IntPtr DOutCreateDefault();

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate void DOutFree(IntPtr device);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate void DOpenPort(IntPtr device, uint portNumber,
            [MarshalAs(UnmanagedType.LPStr)] string portName);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate void DClosePort(IntPtr device);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate uint DGetPortCount(IntPtr device);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate IntPtr DGetPortName(IntPtr device, uint portNumber);// IntPtr bufOut, ref int bufLen);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate void DInSetCallback(IntPtr device, RtMidiCCallback callback, IntPtr userData);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate void DInCancelCallback(IntPtr device);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate void DInIgnoreTypes(IntPtr device, [MarshalAs(UnmanagedType.U1)] bool midiSysex,
            [MarshalAs(UnmanagedType.U1)] bool midiTime, [MarshalAs(UnmanagedType.U1)] bool midiSense);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate double DInGetMessage(IntPtr device, IntPtr message, ref UIntPtr size);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate int DOutSendMessage(IntPtr device, IntPtr message, int length);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate void RtMidiCCallback(double timeStamp, IntPtr message, UIntPtr messageSize,
            IntPtr userData);

        private static DInCreateDefault _inCreateDefault;
        private static DInFree _inFree;
        private static DOutCreateDefault _outCreateDefault;
        private static DOutFree _outFree;
        private static DOpenPort _openPort;
        private static DClosePort _closePort;
        private static DGetPortCount _getPortCount;
        private static DGetPortName _getPortName;
        
        private static DInSetCallback _inSetCallback;
        private static DInCancelCallback _inCancelCallback;
        private static DInIgnoreTypes _inIgnoreTypes;
        private static DInGetMessage _inGetMessage;
        private static DOutSendMessage _outSendMessage;

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr LoadLibrary(string lpFileName);

        [DllImport("kernel32.dll", CharSet = CharSet.Ansi, SetLastError = true)]
        private static extern IntPtr GetProcAddress(IntPtr hModule, string procName);

        internal static void EnsureLoaded()
        {
            if (_module != IntPtr.Zero)
                return;
            lock (LoadLock)
            {
                if (_module != IntPtr.Zero)
                    return;
                Exception last = null;
                foreach (string name in MidiRtMidi.GetNamesSnapshot())
                {
                    try
                    {
                        IntPtr m = LoadLibrary(name);
                        if (m != IntPtr.Zero)
                        {
                            _module = m;
                            Bind();
                            return;
                        }
                        last = new DllNotFoundException("Could not load " + name + " (Win32 error " +
                            Marshal.GetLastWin32Error() + ").");
                    }
                    catch (Exception ex)
                    {
                        last = ex;
                    }
                }
                throw new DllNotFoundException(
                    "RtMidi native library not found. Tried: " +
                    string.Join(", ", MidiRtMidi.GetNamesSnapshot()) + ".", last);
            }
        }

        private static T Load<T>(string name) where T : class
        {
            IntPtr p = GetProcAddress(_module, name);
            if (p == IntPtr.Zero)
                throw new EntryPointNotFoundException("RtMidi DLL missing export: " + name);
            return Marshal.GetDelegateForFunctionPointer(p, typeof(T)) as T;
        }

        private static void Bind()
        {
            _inCreateDefault = Load<DInCreateDefault>("rtmidi_in_create_default");
            _inFree = Load<DInFree>("rtmidi_in_free");
            _outCreateDefault = Load<DOutCreateDefault>("rtmidi_out_create_default");
            _outFree = Load<DOutFree>("rtmidi_out_free");
            _openPort = Load<DOpenPort>("rtmidi_open_port");
            _closePort = Load<DClosePort>("rtmidi_close_port");
            _getPortCount = Load<DGetPortCount>("rtmidi_get_port_count");
            _getPortName = Load<DGetPortName>("rtmidi_get_port_name");
            _inSetCallback = Load<DInSetCallback>("rtmidi_in_set_callback");
            _inCancelCallback = Load<DInCancelCallback>("rtmidi_in_cancel_callback");
            _inIgnoreTypes = Load<DInIgnoreTypes>("rtmidi_in_ignore_types");
            _inGetMessage = Load<DInGetMessage>("rtmidi_in_get_message");
            _outSendMessage = Load<DOutSendMessage>("rtmidi_out_send_message");
        }

        private static int OkOffset { get { return IntPtr.Size * 3; } }

        private static int MsgOffset
        {
            get { return IntPtr.Size == 8 ? 32 : 16; }
        }

        internal static bool ReadWrapperOk(IntPtr wrp)
        {
            if (wrp == IntPtr.Zero)
                return false;
            return Marshal.ReadByte(wrp, OkOffset) != 0;
        }

        internal static string ReadWrapperMsg(IntPtr wrp)
        {
            if (wrp == IntPtr.Zero)
                return "";
            IntPtr p = Marshal.ReadIntPtr(wrp, MsgOffset);
            return p == IntPtr.Zero ? "" : Marshal.PtrToStringAnsi(p) ?? "";
        }

        internal static void ThrowIfNotOk(IntPtr wrp, string what)
        {
            if (!ReadWrapperOk(wrp))
            {
                string m = ReadWrapperMsg(wrp);
                throw new InvalidOperationException(
                    string.IsNullOrEmpty(m) ? "RtMidi error while " + what + "." : m);
            }
        }

        internal static IntPtr InCreateDefault()
        {
            EnsureLoaded();
            IntPtr d = _inCreateDefault();
            if (d == IntPtr.Zero || Marshal.ReadIntPtr(d) == IntPtr.Zero)
            {
                string m = d == IntPtr.Zero ? "allocation failed" : ReadWrapperMsg(d);
                if (d != IntPtr.Zero)
                    _inFree(d);
                throw new InvalidOperationException("rtmidi_in_create_default failed: " + m);
            }
            ThrowIfNotOk(d, "creating MIDI input");
            return d;
        }

        internal static IntPtr OutCreateDefault()
        {
            EnsureLoaded();
            IntPtr d = _outCreateDefault();
            if (d == IntPtr.Zero || Marshal.ReadIntPtr(d) == IntPtr.Zero)
            {
                string m = d == IntPtr.Zero ? "allocation failed" : ReadWrapperMsg(d);
                if (d != IntPtr.Zero)
                    _outFree(d);
                throw new InvalidOperationException("rtmidi_out_create_default failed: " + m);
            }
            ThrowIfNotOk(d, "creating MIDI output");
            return d;
        }

        internal static void InFree(IntPtr d)
        {
            if (d != IntPtr.Zero)
                _inFree(d);
        }

        internal static void OutFree(IntPtr d)
        {
            if (d != IntPtr.Zero)
                _outFree(d);
        }

        internal static void OpenPort(IntPtr d, uint port, string name)
        {
            _openPort(d, port, name ?? "");
            ThrowIfNotOk(d, "opening MIDI port");
        }

        internal static void ClosePort(IntPtr d)
        {
            if (d == IntPtr.Zero)
                return;
            _closePort(d);
        }

        internal static uint GetPortCount(IntPtr d)
        {
            uint n = _getPortCount(d);
            ThrowIfNotOk(d, "querying MIDI port count");
            return n;
        }

        internal static string GetPortName(IntPtr d, uint portNumber)
        {
            /*int need = 0;
            _getPortName(d, portNumber, IntPtr.Zero, ref need);
            ThrowIfNotOk(d, "querying MIDI port name length");
            if (need <= 0)
                return "";
            IntPtr buf = Marshal.AllocHGlobal(need);
            try
            {
                int len = need;
                _getPortName(d, portNumber buf, ref len);
                ThrowIfNotOk(d, "querying MIDI port name");
                return Marshal.PtrToStringAnsi(buf) ?? "";
            }
            finally
            {
                Marshal.FreeHGlobal(buf);
            }
            */
            IntPtr ptr = _getPortName(d, portNumber);
            if (ptr == IntPtr.Zero)
                return string.Empty;

            int len = 0;
            while (Marshal.ReadByte(ptr, len) != 0) len++;

            if (len == 0)
                return string.Empty;

            byte[] bytes = new byte[len];
            Marshal.Copy(ptr, bytes, 0, len);
            return Encoding.UTF8.GetString(bytes, 0, len-2);
        }

        internal static void InSetCallback(IntPtr d, RtMidiCCallback cb, IntPtr user)
        {
            _inSetCallback(d, cb, user);
            ThrowIfNotOk(d, "setting MIDI input callback");
        }

        internal static void InCancelCallback(IntPtr d)
        {
            if (d == IntPtr.Zero)
                return;
            _inCancelCallback(d);
        }

        internal static void InIgnoreTypes(IntPtr d, bool sysex, bool time, bool sense)
        {
            _inIgnoreTypes(d, sysex, time, sense);
        }

        internal static void DrainInput(IntPtr d)
        {
            if (d == IntPtr.Zero)
                return;
            IntPtr buf = Marshal.AllocHGlobal(4096);
            try
            {
                while (true)
                {
                    UIntPtr sz = (UIntPtr)4096;
                    _inGetMessage(d, buf, ref sz);
                    if (!ReadWrapperOk(d))
                        break;
                    if (sz == UIntPtr.Zero)
                        break;
                }
            }
            finally
            {
                Marshal.FreeHGlobal(buf);
            }
        }

        internal static void OutSendBytes(IntPtr d, byte[] data, int length)
        {
            if (length <= 0)
                return;
            IntPtr p = Marshal.AllocHGlobal(length);
            try
            {
                Marshal.Copy(data, 0, p, length);
                int r = _outSendMessage(d, p, length);
                if (r != 0 || !ReadWrapperOk(d))
                    throw new InvalidOperationException(ReadWrapperMsg(d));
            }
            finally
            {
                Marshal.FreeHGlobal(p);
            }
        }

        internal static void OutSendPacked(IntPtr d, int packed, int byteLen)
        {
            byte[] b = new byte[3];
            b[0] = (byte)(packed & 0xFF);
            if (byteLen > 1)
                b[1] = (byte)((packed >> 8) & 0xFF);
            if (byteLen > 2)
                b[2] = (byte)((packed >> 16) & 0xFF);
            OutSendBytes(d, b, byteLen);
        }

        internal static int ShortMessageByteLength(int status)
        {
            int c = status & 0xF0;
            if (c == 0xC0 || c == 0xD0)
                return 2;
            if (status == 0xF1 || status == 0xF3)
                return 2;
            if (status == 0xF2)
                return 3;
            if (status >= 0xF8)
                return 1;
            if (status == 0xF0)
                return 0;
            return 3;
        }
    }
}
