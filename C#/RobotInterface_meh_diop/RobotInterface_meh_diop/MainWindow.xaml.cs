using System.IO.Ports;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using ExtendedSerialPort_NS;

namespace RobotInterface_meh_diop
{
    public partial class MainWindow : Window
    {
        ExtendedSerialPort serialPort1;
        DispatcherTimer timerAffichage;
        Robot robot = new Robot();
        bool boutonEstBleu = false;

        public MainWindow()
        {
            InitializeComponent();

            serialPort1 = new ExtendedSerialPort("COM4", 115200, Parity.None, 8, StopBits.One);
            serialPort1.DataReceived += SerialPort1_DataReceived;
            serialPort1.Open();

            timerAffichage = new DispatcherTimer();
            timerAffichage.Interval = new TimeSpan(0, 0, 0, 0, 100);
            timerAffichage.Tick += TimerAffichage_Tick;
            timerAffichage.Start();
        }

        public void SerialPort1_DataReceived(object? sender, DataReceivedArgs e)
        {
            foreach (byte b in e.Data)
            {
                robot.byteListReceived.Enqueue(b);
            }
        }

        private void TimerAffichage_Tick(object? sender, EventArgs e)
        {
            while (robot.byteListReceived.TryDequeue(out byte b))
            {
                textBoxReception.Text += "0x" + b.ToString("X2") + " ";
            }
        }

        private void buttonEnvoyer_Click(object sender, RoutedEventArgs e)
        {
            if (boutonEstBleu)
            {
                buttonEnvoyer.Background = Brushes.Beige;
                boutonEstBleu = false;
            }
            else
            {
                buttonEnvoyer.Background = Brushes.RoyalBlue;
                boutonEstBleu = true;
            }
            SendMessage();
        }

        private void textBoxEmission_KeyUp(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                SendMessage();
            }
        }

        void SendMessage()
        {
            string message = textBoxEmission.Text.Trim();
            if (message != "")
            {
                serialPort1.WriteLine(message);
            }
            textBoxEmission.Text = "";
        }

        private void buttonEffacer_Click(object sender, RoutedEventArgs e)
        {
            textBoxReception.Clear();
        }

        private void buttonTest_Click(object sender, RoutedEventArgs e)
        {
            byte[] byteList = new byte[20];
            for (int i = 0; i < 20; i++)
            {
                byteList[i] = (byte)(2 * i);
            }
            serialPort1.Write(byteList, 0, byteList.Length);
        }
    }
}
