#region License

/* Copyright (c) 2006 Leslie Sanford */

#endregion

using System;

#pragma warning disable 0067

namespace Sanford.Multimedia.Midi
{
    /// <summary>
    /// Timed MIDI stream playback (formerly implemented with winmm <c>midiStream*</c>).
    /// RtMidi does not offer a scheduled stream API; this type cannot be constructed.
    /// Use <see cref="OutputDevice"/> and schedule events in application code instead.
    /// </summary>
    public sealed class OutputStream : OutputDeviceBase
    {
        public event EventHandler<NoOpEventArgs> NoOpOccurred;

        public OutputStream(int deviceID) : base(deviceID)
        {
            throw new NotSupportedException(
                "OutputStream depended on the Windows winmm MIDI stream API. This library uses RtMidi, which has no equivalent. Use OutputDevice for output, or implement your own scheduler.");
        }

        public override void Close()
        {
            throw new NotSupportedException(
                "OutputStream is not available with the RtMidi backend.");
        }
    }
}
