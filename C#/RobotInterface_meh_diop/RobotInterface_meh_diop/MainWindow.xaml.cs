using System.IO.Ports;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using ExtendedSerialPort_NS;

namespace RobotInterface_meh_diop
{
       


    public partial class MainWindow : Window
    {
        // Déclarés ICI (dans la classe, hors des fonctions) : toutes les fonctions de MainWindow peuvent les utiliser.
        ExtendedSerialPort serialPort1;
        DispatcherTimer timerAffichage;
        Robot robot = new Robot();

        public MainWindow()
        {
            InitializeComponent();

            // Partie 1.2 : le port série (mêmes réglages des deux côtés : 115200 bauds, 8 bits, pas de parité, 1 stop)
            // Change "COM4" si le Gestionnaire de périphériques de Windows indique un autre numéro.
            serialPort1 = new ExtendedSerialPort("COM4", 115200, Parity.None, 8, StopBits.One);
            serialPort1.DataReceived += SerialPort1_DataReceived;
            serialPort1.Open();

            // Timer lié à l'affichage : toutes les 100 ms il vide la FIFO et met à jour l'écran
            timerAffichage = new DispatcherTimer();
            timerAffichage.Interval = new TimeSpan(0, 0, 0, 0, 100);
            timerAffichage.Tick += TimerAffichage_Tick;
            timerAffichage.Start();

            
        }

       
        public void SerialPort1_DataReceived(object? sender, DataReceivedArgs e)
        {
            foreach (byte b in e.Data)
                robot.byteListReceived.Enqueue(b);
        }

        // Appelée par le THREAD D'AFFICHAGE toutes les 100 ms : ici on a le droit de toucher aux TextBox.
        private void TimerAffichage_Tick(object? sender, EventArgs e)
        {
            // Partie 1.4 : on sort les octets un par un de la FIFO
            while (robot.byteListReceived.TryDequeue(out byte b))
            {
                if (checkBoxAfficherOctets.IsChecked == true)
                    textBoxReception.Text += "0x" + b.ToString("X2") + " ";   // X2 = hexadécimal sur 2 caractères

                
            }

            if (robot.receivedText != "")
            {
                textBoxReception.Text += robot.receivedText;
                robot.receivedText = "";
            }
        }

        //*********************************************************************
        // BOUTONS ET CLAVIER
        //*********************************************************************

        bool boutonEstBleu = false;
        private void buttonEnvoyer_Click(object sender, RoutedEventArgs e)
        {
            // Partie 1.1 : alternance de couleur à chaque clic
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
                SendMessage();
        }

        private void buttonEffacer_Click(object sender, RoutedEventArgs e)
        {
            textBoxReception.Clear();
        }

        // Envoie le texte tapé, emballé dans une trame "texte" (fonction 0x0080)
        void SendMessage()
        {
            string message = textBoxEmission.Text.Trim();   // Trim() enlève le retour à la ligne laissé par Entrée
            if (message != "")
            {
                byte[] payload = Encoding.ASCII.GetBytes(message);
                
            }
            textBoxEmission.Text = "";
        }

        // Bouton Test (parties 1.4). En LOOPBACK (Tx relié à Rx), tout ce qui part revient :
        // on doit voir les valeurs s'afficher dans la zone "Supervision".
        private void buttonTest_Click(object sender, RoutedEventArgs e)
        {
            
            byte[] byteList = new byte[20];
            for (int i = 0; i < 20; i++)
                byteList[i] = (byte)(2 * i);
            serialPort1.Write(byteList, 0, byteList.Length);

            
        
            }
        }

        
        
    }

