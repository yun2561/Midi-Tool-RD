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
using System.ComponentModel;

namespace Sanford.Multimedia.Midi
{
    /// <summary>
    /// Represents a MIDI device capable of receiving MIDI events.
    /// </summary>
    public partial class InputDevice : MidiDevice
    {
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                lock (lockObject)
                {
                    if (rtMidiIn != IntPtr.Zero)
                    {
                        RtMidiNative.InCancelCallback(rtMidiIn);
                        RtMidiNative.DrainInput(rtMidiIn);
                        RtMidiNative.ClosePort(rtMidiIn);
                        RtMidiNative.InFree(rtMidiIn);
                        rtMidiIn = IntPtr.Zero;
                    }

                    if (selfGCHandle.IsAllocated)
                        selfGCHandle.Free();

                    if (delegateQueue != null)
                        delegateQueue.Dispose();
                }
            }
            else if (rtMidiIn != IntPtr.Zero)
            {
                RtMidiNative.InCancelCallback(rtMidiIn);
                RtMidiNative.ClosePort(rtMidiIn);
                RtMidiNative.InFree(rtMidiIn);
                rtMidiIn = IntPtr.Zero;
            }

            base.Dispose(disposing);
        }
    }

    /// <summary>
    /// The exception that is thrown when a error occurs with the InputDevice
    /// class.
    /// </summary>
    public class InputDeviceException : MidiDeviceException
    {
        private readonly string text;

        public InputDeviceException(string message) : base(0)
        {
            text = message ?? "";
        }

        public InputDeviceException(int errCode) : base(errCode)
        {
            text = "MIDI input error (code " + errCode + ").";
        }

        public override string Message
        {
            get { return text.Length > 0 ? text : base.Message; }
        }
    }
}
