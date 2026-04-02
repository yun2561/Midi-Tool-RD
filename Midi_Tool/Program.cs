using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Text;

using Sanford.Multimedia.Midi;
using Sanford.Multimedia.Midi.UI;
using Sanford.Multimedia;
using System.Timers;

using System.Windows.Forms;

using System;
using System.Text.RegularExpressions;
using System.Threading;
using System.Runtime.InteropServices;
using System.Reflection;


namespace Midi_Tool
{   
    
    class Program
    {
        public static InputDevice MidiInput;
        public static OutputDevice MidiOutput;
        public static void CommandLine_Write(string info)
        {
            //("yyyy-MM-dd HH:mm:ss:ffff");Midi  Receive---------------->
            Console.WriteLine(DateTime.Now.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss:fff") + "    Midi  Receive---------------->" + "  " + info);
            //Console.WriteLine(DateTime.Now.ToLocalTime().ToString() + "  " + info);
        }
        public static string CommandLine_Read()
        {
            //Console.Write(DateTime.Now.ToLocalTime().ToString() + "  ");
            Console.Write(DateTime.Now.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss:fff") + "  ");
            string info=Console.ReadLine();
            return info;

        }
        public delegate bool ControlCtrlDelegate(int CtrlType);
        [DllImport("kernel32.dll")]
        private static extern bool SetConsoleCtrlHandler(ControlCtrlDelegate HandlerRoutine, bool Add);
        private static ControlCtrlDelegate cancelHandler = new ControlCtrlDelegate(HandlerRoutine);

        public static bool HandlerRoutine(int CtrlType)
        {
            switch (CtrlType)
            {
                case 0:
                    //Console.WriteLine("0工具被强制关闭"); //Ctrl+C关闭  
                    break;
                case 2:
                    //Console.WriteLine("2工具被强制关闭");//按控制台关闭按钮关闭  

                    break;
            }
            if(MidiInput!=null)
            { 
                MidiOutput.Close();
            }
            if (MidiOutput != null)
            {
                MidiInput.Close();
            }
            //Console.ReadLine();
            return false;
        }  
        static void Main(string[] args)
        {
            SetConsoleCtrlHandler(cancelHandler, true);
            //Sanford.Multimedia.Midi s = new Sanford.Multimedia.Midi();

            //Form a=new Sanford.Multimedia.Midi.UI.DeviceDialog();
            //a.Show();

            //a.ShowDialog();
            
            CommandLine_Write("Midi input devices sum:"+InputDevice.DeviceCount.ToString());
            
            

            for(int i=0;i<InputDevice.DeviceCount;i++)
            {
                CommandLine_Write(i.ToString() + " " + InputDevice.GetDeviceCapabilities(i).name.ToString());
            }
            CommandLine_Write( "please choose midi input device id:");
            int MidiInDeviceId = Convert.ToUInt16(CommandLine_Read());
            CommandLine_Write("--------------------------");


            CommandLine_Write("MidiOut total:" + OutputDevice.DeviceCount.ToString());
            for (int i = 0; i < OutputDevice.DeviceCount; i++)
            {
                CommandLine_Write(i.ToString() + " " + OutputDevice.GetDeviceCapabilities(i).name.ToString());
            }
            CommandLine_Write( "please choose midi output device id:");
            
            int MidiOutDeviceId = Convert.ToUInt16(CommandLine_Read());
            CommandLine_Write("--------------------------");

            //InputDevice 
                MidiInput=new InputDevice(MidiInDeviceId);
            MidiInput.StartRecording();
            MidiInput.ChannelMessageReceived += ChanelReceive;
            MidiInput.SysRealtimeMessageReceived += SysRealtime;
            //OutputDevice 
                MidiOutput = new OutputDevice(MidiOutDeviceId);
            //byte[] cmd={0xF0,0x00,0x20,0x32,0x00,0x01,0x0A,0x50,01,0xF7};
            byte[] cmd = { 0xF0, 0x00, 0x20, 0x32, 0x00, 0x01, 0x0C,0x00, 0x50, 01, 0xF7 };
            //00 01 0C 00
            
            SysExMessage syscmd=new SysExMessage(cmd);
            
            //syscmd(cmd);
            //MidiOutput.Send(syscmd);
            MidiInput.InvalidSysExMessageReceived += InvalidSysExReceived;
            while (true)
            {
                CommandLine_Write("please input :");
                string a=CommandLine_Read();
                if(a=="1")
                {
                    cmd[9] = 0x01;
            
                   syscmd=new SysExMessage(cmd);

                    MidiOutput.Send(syscmd);
                    Thread.Sleep(100);
                }
                if(a=="0")
                {
                    cmd[9] = 0x00;

                    syscmd = new SysExMessage(cmd);

                    
                    MidiOutput.Send(syscmd);
                    Thread.Sleep(100);

                }
            }
           
        }
        private static void SysRealtime(object sender, SysRealtimeMessageEventArgs e)
        {
            //CommandLine_Write(e.Message.Command.ToString() + "  " + e.Message.Data1.ToString() + "  " + e.Message.Data2.ToString());
            CommandLine_Write(e.Message.SysRealtimeType.ToString());
        }
        private static void ChanelReceive(object sender, ChannelMessageEventArgs e)
        {
            //CommandLine_Write(e.Message.Command.ToString() + "  " + e.Message.Data1.ToString() + "  " + e.Message.Data2.ToString());
            CommandLine_Write(e.Message.Command.ToString() + "  " + e.Message.Data1.ToString("X") + "  " + e.Message.Data2.ToString("X"));
        }
        private static void InvalidSysExReceived(object sender, InvalidSysExMessageEventArgs e)
        {
            CommandLine_Write(e.MessageData.ToString());
        }
    }
}
