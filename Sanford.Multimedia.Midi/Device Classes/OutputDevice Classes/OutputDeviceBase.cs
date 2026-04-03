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
using Sanford.Threading;

namespace Sanford.Multimedia.Midi
{
    public abstract class OutputDeviceBase : MidiDevice
    {
        protected delegate void GenericDelegate<T>(T args);

        protected DelegateQueue delegateQueue = new DelegateQueue();

        protected readonly object lockObject = new object();

        protected int bufferCount = 0;

        protected IntPtr rtMidiOut = IntPtr.Zero;

        protected int hndle = 0;

        protected static int NextOutputLogicalHandle;

        public OutputDeviceBase(int deviceID) : base(deviceID)
        {
        }

        ~OutputDeviceBase()
        {
            Dispose(false);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                delegateQueue.Dispose();
            }

            base.Dispose(disposing);
        }

        public virtual void Send(ChannelMessage message)
        {
            #region Require

            if (IsDisposed)
            {
                throw new ObjectDisposedException(this.GetType().Name);
            }

            #endregion

            Send(message.Message);
        }

        public virtual void Send(SysExMessage message)
        {
            #region Require

            if (IsDisposed)
            {
                throw new ObjectDisposedException(this.GetType().Name);
            }

            #endregion

            lock (lockObject)
            {
                byte[] data = message.GetBytes();
                try
                {
                    RtMidiNative.OutSendBytes(rtMidiOut, data, data.Length);
                }
                catch (InvalidOperationException ex)
                {
                    throw new OutputDeviceException(ex.Message);
                }
            }
        }

        public virtual void Send(SysCommonMessage message)
        {
            #region Require

            if (IsDisposed)
            {
                throw new ObjectDisposedException(this.GetType().Name);
            }

            #endregion

            Send(message.Message);
        }

        public virtual void Send(SysRealtimeMessage message)
        {
            #region Require

            if (IsDisposed)
            {
                throw new ObjectDisposedException(this.GetType().Name);
            }

            #endregion

            Send(message.Message);
        }

        public override void Reset()
        {
            #region Require

            if (IsDisposed)
            {
                throw new ObjectDisposedException(this.GetType().Name);
            }

            #endregion

            lock (lockObject)
            {
                while (bufferCount > 0)
                {
                    Monitor.Wait(lockObject);
                }

                Monitor.PulseAll(lockObject);
            }
        }

        protected void Send(int message)
        {
            lock (lockObject)
            {
                int st = message & 0xFF;
                int len = RtMidiNative.ShortMessageByteLength(st);
                if (len <= 0)
                    return;

                try
                {
                    RtMidiNative.OutSendPacked(rtMidiOut, message, len);
                }
                catch (InvalidOperationException ex)
                {
                    throw new OutputDeviceException(ex.Message);
                }
            }
        }

        public static MidiOutCaps GetDeviceCapabilities(int deviceID)
        {
            IntPtr d = RtMidiNative.OutCreateDefault();
            try
            {
                uint n = RtMidiNative.GetPortCount(d);
                if (deviceID < 0 || deviceID >= n)
                    throw new OutputDeviceException("Invalid MIDI output device index.");

                string name = RtMidiNative.GetPortName(d, (uint)deviceID);
                MidiOutCaps caps = new MidiOutCaps();
                caps.name = name.Length > 31 ? name.Substring(0, 31) : name;
                return caps;
            }
            finally
            {
                RtMidiNative.OutFree(d);
            }
        }

        protected virtual void HandleMessage(int handle, int msg, int instance, int param1, int param2)
        {
        }

        public override void Dispose()
        {
            #region Guard

            if (IsDisposed)
            {
                return;
            }

            #endregion

            lock (lockObject)
            {
                Close();
            }
        }

        public override int Handle
        {
            get
            {
                return hndle;
            }
        }

        public static int DeviceCount
        {
            get
            {
                IntPtr d = RtMidiNative.OutCreateDefault();
                try
                {
                    return (int)RtMidiNative.GetPortCount(d);
                }
                finally
                {
                    RtMidiNative.OutFree(d);
                }
            }
        }
    }
}
