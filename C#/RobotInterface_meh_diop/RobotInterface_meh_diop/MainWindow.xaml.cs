using System.IO.Ports;
using System.Net;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Windows.Threading;
using ExtendedSerialPort_NS;
using static System.Runtime.InteropServices.JavaScript.JSType;





namespace RobotInterface_meh_diop
{
    //Robot robot = new Robot();
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>

    public partial class MainWindow : Window
    {
        ExtendedSerialPort serialPort1;
        
       


        public MainWindow()
        {

            InitializeComponent();
            DispatcherTimer timerAffichage;
            serialPort1 = new ExtendedSerialPort("COM4", 115200, Parity.None, 8, StopBits.One);
            serialPort1.DataReceived += SerialPort1_DataReceived;
            serialPort1.Open();
            timerAffichage = new DispatcherTimer();
            timerAffichage.Interval = new TimeSpan(0, 0, 0, 0, 100);
            timerAffichage.Tick += TimerAffichage_Tick;
            timerAffichage.Start();
            Robot robot = new Robot();
            //string robot.receivedText = "";
        }
        
        private void TimerAffichage_Tick(object? sender, EventArgs e)
        {
            if (robot.receivedText != "")
            {
                textBoxReception.Text += robot.receivedText;
                robot.receivedText = "";
            }
        }

        public void SerialPort1_DataReceived(object sender, DataReceivedArgs e)
        {
            robot.receivedText += Encoding.UTF8.GetString(e.Data, 0, e.Data.Length);            
        }
        bool boutonEstBleu = false;
        private void buttonEnvoyer_Click(object sender, RoutedEventArgs e)
        {
            // Alternance de couleur : si c'est bleu on passe en beige, sinon en bleu
            if (boutonEstBleu == true)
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
        private void buttonEffacer_Click(object sender, RoutedEventArgs e)
        {
            if (textBoxReception.Text != "")
            {
                textBoxReception.Clear();
            }
        }


        void SendMessage()
        {
            // On récupère le texte et Trim() enlève le retour à la ligne laissé par Entrée
            string message = textBoxEmission.Text.Trim();

            // On n'envoie que s'il reste vraiment quelque chose à envoyer
            if (message != "")
            {
                serialPort1.WriteLine(message);   // envoi sur le port série
            }
            //textBoxReception.Text = textBoxEmission.Text;
            

            // On vide la case dans tous les cas (même s'il n'y avait qu'un retour à la ligne)
            textBoxEmission.Text = "";
        }

        private void textBoxEmission_KeyUp(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)   // si la touche relâchée est Entrée
            {
                SendMessage();
                
           
            }
        }
    }
}



