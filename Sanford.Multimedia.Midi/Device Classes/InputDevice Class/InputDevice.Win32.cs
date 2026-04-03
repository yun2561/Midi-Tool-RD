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

namespace Sanford.Multimedia.Midi
{
    public partial class InputDevice
    {
        private static readonly RtMidiNative.RtMidiCCallback RtmidiInputThunk = OnRtMidiInputStatic;

        private static void OnRtMidiInputStatic(double timeStamp, IntPtr message, UIntPtr messageSize,
            IntPtr userData)
        {
            if (userData == IntPtr.Zero || message == IntPtr.Zero)
                return;

            GCHandle gch;
            try
            {
                gch = GCHandle.FromIntPtr(userData);
            }
            catch
            {
                return;
            }

            InputDevice dev = gch.Target as InputDevice;
            if (dev == null)
                return;

            int n = (int)messageSize.ToUInt32();
            if (n <= 0)
                return;

            lock (dev.lockObject)
            {
                if (!dev.recording)
                    return;
            }

            byte[] buf = new byte[n];
            Marshal.Copy(message, buf, 0, n);

            if (n <= 3)
            {
                int packed = buf[0];
                if (n > 1)
                    packed |= buf[1] << 8;
                if (n > 2)
                    packed |= buf[2] << 16;
                dev.delegateQueue.Post(dev.HandleShortMessage, packed);
            }
            else
            {
                dev.delegateQueue.Post(dev.HandleRtMidiSysExPayload, buf);
            }
        }
    }
}
