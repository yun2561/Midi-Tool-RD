#region License

/* Copyright (c) 2006 Leslie Sanford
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
using System.Threading;
using Sanford.Threading;

namespace Sanford.Multimedia.Midi
{
    public partial class InputDevice : MidiDevice
    {
        #region Construction

        /// <summary>
        /// Initializes a new instance of the InputDevice class with the 
        /// specified device ID.
        /// </summary>
        public InputDevice(int deviceID) : base(deviceID)
        {
            rtMidiIn = RtMidiNative.InCreateDefault();
            uint n = RtMidiNative.GetPortCount(rtMidiIn);
            if (deviceID < 0 || deviceID >= n)
            {
                RtMidiNative.InFree(rtMidiIn);
                rtMidiIn = IntPtr.Zero;
                throw new InputDeviceException("Invalid MIDI input device index.");
            }

            RtMidiNative.OpenPort(rtMidiIn, (uint)deviceID, "Sanford.Multimedia.Midi.Input");
            handle = Interlocked.Increment(ref NextInputLogicalHandle);
            selfGCHandle = GCHandle.Alloc(this, GCHandleType.Normal);
            delegateQueue = new DelegateQueue();
        }

        private static int NextInputLogicalHandle;

        ~InputDevice()
        {
            if (!IsDisposed && rtMidiIn != IntPtr.Zero)
            {
                RtMidiNative.InCancelCallback(rtMidiIn);
                RtMidiNative.ClosePort(rtMidiIn);
                RtMidiNative.InFree(rtMidiIn);
            }
        }

        #endregion
    }
}