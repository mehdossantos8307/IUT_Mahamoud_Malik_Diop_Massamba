
using System.IO.Ports;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using ExtendedSerialPort_NS;
using System.Text;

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

            serialPort1 = new ExtendedSerialPort(
                "COM4", 115200, Parity.None, 8, StopBits.One);

            serialPort1.DataReceived += SerialPort1_DataReceived;
            serialPort1.Open();

            timerAffichage = new DispatcherTimer();
            timerAffichage.Interval =
                new TimeSpan(0, 0, 0, 0, 100);

            timerAffichage.Tick += TimerAffichage_Tick;
            timerAffichage.Start();
        }

       
        // RECEPTION DES OCTETS
        

        public void SerialPort1_DataReceived(
            object? sender, DataReceivedArgs e)
        {
            foreach (byte b in e.Data)
            {
                robot.byteListReceived.Enqueue(b);
            }
        }

        private void TimerAffichage_Tick(
            object? sender, EventArgs e)
        {
            while (robot.byteListReceived.TryDequeue(out byte b))
            {
                textBoxReception.AppendText(
                    "0x" + b.ToString("X2") + " ");

                // Décodage de chaque octet reçu
                DecodeMessage(b);
            }
        }

        
        // ENVOI DE MESSAGES SIMPLES
       

        private void buttonEnvoyer_Click(
            object sender, RoutedEventArgs e)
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

        private void textBoxEmission_KeyUp(
            object sender, KeyEventArgs e)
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

        private void buttonEffacer_Click(
            object sender, RoutedEventArgs e)
        {
            textBoxReception.Clear();
        }

        // BOUTON DE TEST
        

        private void buttonTest_Click(
            object sender, RoutedEventArgs e)
        {
            string s = "Bonjour";

            byte[] payload = Encoding.ASCII.GetBytes(s);

            UartEncodeAndSendMessage(
                0x0080, payload.Length, payload);
        }

        
        // CALCUL DU CHECKSUM
        

        byte CalculateChecksum(
            int msgFunction,
            int msgPayloadLength,
            byte[] msgPayload)
        {
            byte checksum = 0xFE;

            // Commande (2 octets)
            checksum ^= 0x00;
            checksum ^= (byte)msgFunction;

            // Longueur du payload (2 octets)
            checksum ^= (byte)(msgPayloadLength >> 8);
            checksum ^= (byte)msgPayloadLength;

            // Données du payload
            for (int i = 0; i < msgPayloadLength; i++)
            {
                checksum ^= msgPayload[i];
            }

            return checksum;
        }

        // ENCODAGE ET ENVOI D'UNE TRAME
      

        void UartEncodeAndSendMessage(
            int msgFunction,
            int msgPayloadLength,
            byte[] msgPayload)
        {
            byte[] message = new byte[6 + msgPayloadLength];

            // Start Of Frame
            message[0] = 0xFE;

            // Commande (2 octets)
            message[1] = 0x00;
            message[2] = (byte)msgFunction;

            // Payload Length (2 octets)
            message[3] = (byte)(msgPayloadLength >> 8);
            message[4] = (byte)msgPayloadLength;

            // Payload
            for (int i = 0; i < msgPayloadLength; i++)
            {
                message[5 + i] = msgPayload[i];
            }

            // Checksum
            message[5 + msgPayloadLength] =
                CalculateChecksum(
                    msgFunction,
                    msgPayloadLength,
                    msgPayload);

            // Envoi de la trame
            serialPort1.SendMessage(this, message);
        }

        
        // DECODAGE DES MESSAGES
       

        public enum StateReception
        {
            Waiting,
            FunctionMSB,
            FunctionLSB,
            PayloadLengthMSB,
            PayloadLengthLSB,
            Payload,
            CheckSum
        }

        StateReception rcvState = StateReception.Waiting;

        int msgDecodedFunction = 0;
        int msgDecodedPayloadLength = 0;

        byte[] msgDecodedPayload = Array.Empty<byte>();

        int msgDecodedPayloadIndex = 0;

        byte receivedChecksum = 0;

        const int MAX_PAYLOAD_LENGTH = 1024;

        
        // FONCTION DE DECODAGE
       

        private void DecodeMessage(byte c)
        {
            switch (rcvState)
            {
                // Attente du début de trame
                case StateReception.Waiting:

                    if (c == 0xFE)
                    {
                        rcvState = StateReception.FunctionMSB;
                    }

                    break;

                // Premier octet de la commande
                case StateReception.FunctionMSB:

                    if (c == 0x00)
                    {
                        msgDecodedFunction = 0;
                        rcvState = StateReception.FunctionLSB;
                    }
                    else if (c == 0xFE)
                    {
                        // Nouveau début de trame
                        rcvState = StateReception.FunctionMSB;
                    }
                    else
                    {
                        rcvState = StateReception.Waiting;
                    }

                    break;

                // Deuxième octet de la commande
                case StateReception.FunctionLSB:

                    msgDecodedFunction = c;
                    rcvState = StateReception.PayloadLengthMSB;

                    break;

                // Premier octet de la longueur
                case StateReception.PayloadLengthMSB:

                    msgDecodedPayloadLength = c << 8;
                    rcvState = StateReception.PayloadLengthLSB;

                    break;

                // Deuxième octet de la longueur
                case StateReception.PayloadLengthLSB:

                    msgDecodedPayloadLength |= c;

                    // Vérification de la taille maximale
                    if (msgDecodedPayloadLength > MAX_PAYLOAD_LENGTH)
                    {
                        textBoxReception.AppendText(
                            "\nErreur : payload trop grand !\n");

                        rcvState = StateReception.Waiting;
                    }
                    else
                    {
                        msgDecodedPayloadIndex = 0;

                        // Allocation du tableau à la taille reçue
                        msgDecodedPayload =
                            new byte[msgDecodedPayloadLength];

                        if (msgDecodedPayloadLength == 0)
                        {
                            rcvState = StateReception.CheckSum;
                        }
                        else
                        {
                            rcvState = StateReception.Payload;
                        }
                    }

                    break;

                // Réception des données
                case StateReception.Payload:

                    msgDecodedPayload[msgDecodedPayloadIndex] = c;

                    msgDecodedPayloadIndex++;

                    if (msgDecodedPayloadIndex >= msgDecodedPayloadLength)
                    {
                        rcvState = StateReception.CheckSum;
                    }

                    break;

                // Vérification du checksum
                case StateReception.CheckSum:

                    receivedChecksum = c;

                    byte calculatedChecksum = CalculateChecksum(
                        msgDecodedFunction,
                        msgDecodedPayloadLength,
                        msgDecodedPayload
                    );

                    if (calculatedChecksum == receivedChecksum)
                    {
                        // Message valide
                        textBoxReception.AppendText(
                            "\nMessage valide !\n");

                        textBoxReception.AppendText(
                            "Fonction : 0x" +
                            msgDecodedFunction.ToString("X4") + "\n");

                        textBoxReception.AppendText(
                            "Payload : " +
                            Encoding.ASCII.GetString(msgDecodedPayload) +
                            "\n");
                    }
                    else
                    {
                        // Message invalide
                        textBoxReception.AppendText(
                            "\nErreur checksum !\n");
                    }

                    // Retour à l'attente d'une nouvelle trame
                    rcvState = StateReception.Waiting;

                    break;

                default:

                    rcvState = StateReception.Waiting;

                    break;
            }
        }
    }
}
