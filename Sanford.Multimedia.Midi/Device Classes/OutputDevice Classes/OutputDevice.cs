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
using System.Threading;

namespace Sanford.Multimedia.Midi
{
    /// <summary>
    /// Represents a device capable of sending MIDI messages.
    /// </summary>
    public sealed class OutputDevice : OutputDeviceBase
    {
        private bool runningStatusEnabled = false;

        private int runningStatus = 0;

        #region Construction

        /// <summary>
        /// Initializes a new instance of the OutputDevice class.
        /// </summary>
        public OutputDevice(int deviceID) : base(deviceID)
        {
            rtMidiOut = RtMidiNative.OutCreateDefault();
            uint n = RtMidiNative.GetPortCount(rtMidiOut);
            if (deviceID < 0 || deviceID >= n)
            {
                RtMidiNative.OutFree(rtMidiOut);
                rtMidiOut = IntPtr.Zero;
                throw new OutputDeviceException("Invalid MIDI output device index.");
            }

            RtMidiNative.OpenPort(rtMidiOut, (uint)deviceID, "Sanford.Multimedia.Midi.Output");
            hndle = Interlocked.Increment(ref NextOutputLogicalHandle);
        }

        #endregion

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                lock (lockObject)
                {
                    Reset();

                    if (rtMidiOut != IntPtr.Zero)
                    {
                        RtMidiNative.ClosePort(rtMidiOut);
                        RtMidiNative.OutFree(rtMidiOut);
                        rtMidiOut = IntPtr.Zero;
                    }
                }
            }
            else if (rtMidiOut != IntPtr.Zero)
            {
                RtMidiNative.ClosePort(rtMidiOut);
                RtMidiNative.OutFree(rtMidiOut);
                rtMidiOut = IntPtr.Zero;
            }

            base.Dispose(disposing);
        }

        /// <summary>
        /// Closes the OutputDevice.
        /// </summary>
        public override void Close()
        {
            #region Guard

            if (IsDisposed)
            {
                return;
            }

            #endregion

            Dispose(true);
        }

        /// <summary>
        /// Resets the OutputDevice.
        /// </summary>
        public override void Reset()
        {
            #region Require

            if (IsDisposed)
            {
                throw new ObjectDisposedException(this.GetType().Name);
            }

            #endregion

            runningStatus = 0;

            base.Reset();
        }

        public override void Send(ChannelMessage message)
        {
            #region Require

            if (IsDisposed)
            {
                throw new ObjectDisposedException(this.GetType().Name);
            }

            #endregion

            lock (lockObject)
            {
                if (runningStatusEnabled)
                {
                    if (message.Status == runningStatus)
                    {
                        int d1 = (message.Message >> 8) & 0xFF;
                        int d2 = (message.Message >> 16) & 0xFF;
                        Send(runningStatus | (d1 << 8) | (d2 << 16));
                    }
                    else
                    {
                        Send(message.Message);
                        runningStatus = message.Status;
                    }
                }
                else
                {
                    Send(message.Message);
                }
            }
        }

        public override void Send(SysExMessage message)
        {
            runningStatus = 0;

            base.Send(message);
        }

        public override void Send(SysCommonMessage message)
        {
            #region Require

            if (IsDisposed)
            {
                throw new ObjectDisposedException(this.GetType().Name);
            }

            #endregion

            runningStatus = 0;

            base.Send(message);
        }

        #region Properties

        /// <summary>
        /// Gets or sets a value indicating whether the OutputDevice uses
        /// a running status.
        /// </summary>
        public bool RunningStatusEnabled
        {
            get
            {
                return runningStatusEnabled;
            }
            set
            {
                runningStatusEnabled = value;
                runningStatus = 0;
            }
        }

        #endregion
    }

    /// <summary>
    /// The exception that is thrown when a error occurs with the OutputDevice
    /// class.
    /// </summary>
    public class OutputDeviceException : MidiDeviceException
    {
        private readonly string text;

        public OutputDeviceException(string message) : base(0)
        {
            text = message ?? "";
        }

        public OutputDeviceException(int errCode) : base(errCode)
        {
            text = "MIDI output error (code " + errCode + ").";
        }

        public override string Message
        {
            get { return text.Length > 0 ? text : base.Message; }
        }
    }
}
