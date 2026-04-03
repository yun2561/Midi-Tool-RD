#region License

/* Copyright (c) 2005 Leslie Sanford
 * 
 * Permission is hereby granted, free of charge, to any person obtaining a copy 
 * of this software and associated documentation files (the "Software"), to 
 * deal in the Software without restriction, including without limitation the 
 * rights to use, copy, modify, merge, publish, distribute, sublicense, and/or 
 * sell copies of the Software, and to permit persons to whom the Software is 
 * furnished to do so, subject to the following conditions:
 * 
 * The above copyright notice and this permission notice shall be included in 
 * all copies or substantial portions of the Software. 
 * 
 * THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR 
 * IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY, 
 * FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE 
 * AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER 
 * LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, 
 * OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN 
 * THE SOFTWARE.
 */

#endregion

#region Contact

/*
 * Leslie Sanford
 * Email: jabberdabber@hotmail.com
 */

#endregion

using System;
using System.Runtime.InteropServices;

namespace Sanford.Multimedia.Midi
{
    public partial class InputDevice
    {
        public override void Close()
        {
            #region Guard

            if(IsDisposed)
            {
                return;
            }

            #endregion

            Dispose(true);
        }

        public void StartRecording()
        {
            #region Require

            if(IsDisposed)
            {
                throw new ObjectDisposedException("InputDevice");
            }

            #endregion

            #region Guard

            if(recording)
            {
                return;
            }

            #endregion

            lock (lockObject)
            {
                RtMidiNative.InSetCallback(rtMidiIn, RtmidiInputThunk, GCHandle.ToIntPtr(selfGCHandle));
                RtMidiNative.InIgnoreTypes(rtMidiIn, false, false, false);
                RtMidiNative.ThrowIfNotOk(rtMidiIn, "starting MIDI input");
                recording = true;
            }
        }

        public void StopRecording()
        {
            #region Require

            if(IsDisposed)
            {
                throw new ObjectDisposedException("InputDevice");
            }

            #endregion

            #region Guard

            if(!recording)
            {
                return;
            }

            #endregion

            lock (lockObject)
            {
                RtMidiNative.InCancelCallback(rtMidiIn);
                RtMidiNative.DrainInput(rtMidiIn);
                recording = false;
            }
        }

        public override void Reset()
        {
            #region Require

            if(IsDisposed)
            {
                throw new ObjectDisposedException("InputDevice");
            }

            #endregion

            lock (lockObject)
            {
                resetting = true;

                RtMidiNative.InCancelCallback(rtMidiIn);
                RtMidiNative.DrainInput(rtMidiIn);
                recording = false;
                resetting = false;
            }
        }
        
        public static MidiInCaps GetDeviceCapabilities(int deviceID)
        {
            IntPtr d = RtMidiNative.InCreateDefault();
            try
            {
                uint n = RtMidiNative.GetPortCount(d);
                if (deviceID < 0 || deviceID >= n)
                    throw new InputDeviceException("Invalid MIDI input device index.");

                string name = RtMidiNative.GetPortName(d, (uint)deviceID);
                MidiInCaps caps = new MidiInCaps();
                caps.name = TrimMidiCapsName(name);
                return caps;
            }
            finally
            {
                RtMidiNative.InFree(d);
            }
        }

        private static string TrimMidiCapsName(string name)
        {
            if (string.IsNullOrEmpty(name))
                return "";
            return name.Length > 31 ? name.Substring(0, 31) : name;
        }

        public override void Dispose()
        {
            #region Guard

            if(IsDisposed)
            {
                return;
            }

            #endregion

            Dispose(true);
        }
    }
}
