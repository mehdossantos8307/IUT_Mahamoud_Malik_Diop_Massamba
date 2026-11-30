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
    // Partie 3.1.3 : les numéros de fonction des messages (doivent être LES MÊMES que dans UART_Protocol.h du dsPIC)
    public enum MsgFunction
    {
        Texte = 0x0080,
        Led = 0x0020,
        Telemetres = 0x0030,
        Vitesses = 0x0040,
        RobotState = 0x0050,
        SetRobotState = 0x0051,
        SetRobotManualControl = 0x0052
    }

    // Partie 3.2.1 : les états du robot (doivent être LES MÊMES numéros que dans main.h du dsPIC)
    public enum StateRobot
    {
        STATE_ATTENTE = 0,
        STATE_ATTENTE_EN_COURS = 1,
        STATE_AVANCE = 2,
        STATE_AVANCE_EN_COURS = 3,
        STATE_TOURNE_GAUCHE = 4,
        STATE_TOURNE_GAUCHE_EN_COURS = 5,
        STATE_TOURNE_DROITE = 6,
        STATE_TOURNE_DROITE_EN_COURS = 7,
        STATE_TOURNE_SUR_PLACE_GAUCHE = 8,
        STATE_TOURNE_SUR_PLACE_GAUCHE_EN_COURS = 9,
        STATE_TOURNE_SUR_PLACE_DROITE = 10,
        STATE_TOURNE_SUR_PLACE_DROITE_EN_COURS = 11,
        STATE_ARRET = 12,
        STATE_ARRET_EN_COURS = 13,
        STATE_RECULE = 14,
        STATE_RECULE_EN_COURS = 15,
        STATE_FROLEMENT_GAUCHE = 16,
        STATE_FROLEMENT_GAUCHE_EN_COURS = 17,
        STATE_FROLEMENT_DROITE = 18,
        STATE_FROLEMENT_DROITE_EN_COURS = 19
    }

    // Partie 3.1.2 : les étapes de la machine à états qui reconstruit un message octet par octet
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

            // Partie 3.2.3 (version avec la bibliothèque KeyboardHook du prof) : voir le bas du fichier.
        }

        //*********************************************************************
        // RÉCEPTION
        //*********************************************************************

        // Appelée par le THREAD DU PORT SÉRIE (pas celui de l'affichage) :
        // on ne touche donc à AUCUN élément graphique ici, on range juste les octets dans la FIFO.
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

                // Partie 3.1.2 : chaque octet passe dans le décodeur de trames
                DecodeMessage(b);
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
                UartEncodeAndSendMessage((int)MsgFunction.Texte, payload.Length, payload);
            }
            textBoxEmission.Text = "";
        }

        // Bouton Test (parties 1.4 et 3.1.3). En LOOPBACK (Tx relié à Rx), tout ce qui part revient :
        // on doit voir les valeurs s'afficher dans la zone "Supervision".
        private void buttonTest_Click(object sender, RoutedEventArgs e)
        {
            // 1.4 : 20 octets "bruts", sans protocole (on les voit en cochant "Afficher les octets")
            byte[] byteList = new byte[20];
            for (int i = 0; i < 20; i++)
                byteList[i] = (byte)(2 * i);
            serialPort1.Write(byteList, 0, byteList.Length);

            // 3.1.1 : "Bonjour" en fonction 0x0080 -> le checksum doit valoir 0x38
            byte[] bonjour = Encoding.ASCII.GetBytes("Bonjour");
            UartEncodeAndSendMessage((int)MsgFunction.Texte, bonjour.Length, bonjour);

            // 3.1.3 : un message de chaque type
            UartEncodeAndSendMessage((int)MsgFunction.Led, 2, new byte[] { 1, 1 });              // LED 1 allumée
            UartEncodeAndSendMessage((int)MsgFunction.Telemetres, 3, new byte[] { 40, 25, 60 }); // gauche, centre, droit
            UartEncodeAndSendMessage((int)MsgFunction.Vitesses, 2, new byte[] { 30, 20 });       // gauche, droite
        }

        // Partie 3.2.2 : bascule entre mode automatique et mode manuel
        private void buttonModeAuto_Click(object sender, RoutedEventArgs e)
        {
            robot.autoControlActivated = !robot.autoControlActivated;
            byte valeur = robot.autoControlActivated ? (byte)1 : (byte)0;   // 1 = auto, 0 = manuel
            UartEncodeAndSendMessage((int)MsgFunction.SetRobotManualControl, 1, new byte[] { valeur });

            if (robot.autoControlActivated)
                buttonModeAuto.Content = "Passer en mode MANUEL";
            else
                buttonModeAuto.Content = "Passer en mode AUTO";
        }

        // Partie 3.2.3 : pilotage au clavier.
        // Cette version marche quand la fenêtre est sélectionnée (pas besoin de DLL externe).
        private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (robot.autoControlActivated)
                return;   // en mode auto, le clavier ne pilote pas le robot

            StateRobot? etat = null;
            switch (e.Key)
            {
                case Key.Left: etat = StateRobot.STATE_TOURNE_SUR_PLACE_GAUCHE; break;
                case Key.Right: etat = StateRobot.STATE_TOURNE_SUR_PLACE_DROITE; break;
                case Key.Up: etat = StateRobot.STATE_AVANCE; break;
                case Key.Down: etat = StateRobot.STATE_ARRET; break;
                case Key.PageDown: etat = StateRobot.STATE_RECULE; break;
            }

            if (etat != null)
            {
                UartEncodeAndSendMessage((int)MsgFunction.SetRobotState, 1, new byte[] { (byte)etat.Value });
                e.Handled = true;   // la flèche ne déplace pas le curseur dans les TextBox
            }
        }

        //*********************************************************************
        // PROTOCOLE : ENCODAGE (partie 3.1.1)
        // Trame = 0xFE | fonction (2 octets) | taille (2 octets) | payload (n octets) | checksum (1 octet)
        //*********************************************************************

        // Checksum = OU EXCLUSIF (^) de tous les octets de la trame, sauf le checksum lui-même
        byte CalculateChecksum(int msgFunction, int msgPayloadLength, byte[] msgPayload)
        {
            byte checksum = 0;
            checksum ^= 0xFE;
            checksum ^= (byte)(msgFunction >> 8);        // octet de poids fort (MSB)
            checksum ^= (byte)(msgFunction >> 0);        // octet de poids faible (LSB)
            checksum ^= (byte)(msgPayloadLength >> 8);
            checksum ^= (byte)(msgPayloadLength >> 0);
            for (int i = 0; i < msgPayloadLength; i++)
                checksum ^= msgPayload[i];
            return checksum;
        }

        void UartEncodeAndSendMessage(int msgFunction, int msgPayloadLength, byte[] msgPayload)
        {
            byte[] trame = new byte[6 + msgPayloadLength];   // 1 + 2 + 2 + n + 1
            int pos = 0;
            trame[pos++] = 0xFE;
            trame[pos++] = (byte)(msgFunction >> 8);
            trame[pos++] = (byte)(msgFunction >> 0);
            trame[pos++] = (byte)(msgPayloadLength >> 8);
            trame[pos++] = (byte)(msgPayloadLength >> 0);
            for (int i = 0; i < msgPayloadLength; i++)
                trame[pos++] = msgPayload[i];
            trame[pos++] = CalculateChecksum(msgFunction, msgPayloadLength, msgPayload);

            serialPort1.Write(trame, 0, pos);
        }

        //*********************************************************************
        // PROTOCOLE : DÉCODAGE (partie 3.1.2)
        // On reçoit les octets UN PAR UN, donc il faut se souvenir d'où on en est : machine à états.
        //*********************************************************************

        StateReception rcvState = StateReception.Waiting;
        int msgDecodedFunction = 0;
        int msgDecodedPayloadLength = 0;
        byte[] msgDecodedPayload = new byte[0];
        int msgDecodedPayloadIndex = 0;
        const int TAILLE_MAX_PAYLOAD = 128;

        private void DecodeMessage(byte c)
        {
            switch (rcvState)
            {
                case StateReception.Waiting:
                    if (c == 0xFE)                       // début de trame trouvé
                        rcvState = StateReception.FunctionMSB;
                    break;

                case StateReception.FunctionMSB:
                    msgDecodedFunction = c << 8;
                    rcvState = StateReception.FunctionLSB;
                    break;

                case StateReception.FunctionLSB:
                    msgDecodedFunction += c;
                    rcvState = StateReception.PayloadLengthMSB;
                    break;

                case StateReception.PayloadLengthMSB:
                    msgDecodedPayloadLength = c << 8;
                    rcvState = StateReception.PayloadLengthLSB;
                    break;

                case StateReception.PayloadLengthLSB:
                    msgDecodedPayloadLength += c;
                    if (msgDecodedPayloadLength > TAILLE_MAX_PAYLOAD)
                    {
                        rcvState = StateReception.Waiting;   // taille absurde : trame abîmée, on abandonne
                    }
                    else
                    {
                        msgDecodedPayload = new byte[msgDecodedPayloadLength];   // on connaît enfin la taille
                        msgDecodedPayloadIndex = 0;
                        if (msgDecodedPayloadLength == 0)
                            rcvState = StateReception.CheckSum;
                        else
                            rcvState = StateReception.Payload;
                    }
                    break;

                case StateReception.Payload:
                    msgDecodedPayload[msgDecodedPayloadIndex++] = c;
                    if (msgDecodedPayloadIndex >= msgDecodedPayloadLength)
                        rcvState = StateReception.CheckSum;
                    break;

                case StateReception.CheckSum:
                    byte calculatedChecksum = CalculateChecksum(msgDecodedFunction, msgDecodedPayloadLength, msgDecodedPayload);
                    byte receivedChecksum = c;
                    if (calculatedChecksum == receivedChecksum)
                    {
                        // Succès : on a un message valide
                        ProcessDecodedMessage(msgDecodedFunction, msgDecodedPayloadLength, msgDecodedPayload);
                    }
                    else
                    {
                        robot.receivedText += "\n[Trame rejetée : mauvais checksum]";
                    }
                    rcvState = StateReception.Waiting;
                    break;

                default:
                    rcvState = StateReception.Waiting;
                    break;
            }
        }

        //*********************************************************************
        // TRAITEMENT DES MESSAGES REÇUS (parties 3.1.3 et 3.2.1)
        //*********************************************************************

        void ProcessDecodedMessage(int msgFunction, int msgPayloadLength, byte[] msgPayload)
        {
            switch ((MsgFunction)msgFunction)
            {
                case MsgFunction.Texte:
                    robot.receivedText += "\nTexte reçu : " + Encoding.ASCII.GetString(msgPayload, 0, msgPayloadLength);
                    break;

                case MsgFunction.Led:
                    if (msgPayloadLength >= 2)
                    {
                        bool allumee = msgPayload[1] == 1;
                        if (msgPayload[0] == 1) checkBoxLed1.IsChecked = allumee;
                        if (msgPayload[0] == 2) checkBoxLed2.IsChecked = allumee;
                        if (msgPayload[0] == 3) checkBoxLed3.IsChecked = allumee;
                    }
                    break;

                case MsgFunction.Telemetres:
                    if (msgPayloadLength >= 3)
                    {
                        robot.distanceTelemetreGauche = msgPayload[0];
                        robot.distanceTelemetreCentre = msgPayload[1];
                        robot.distanceTelemetreDroit = msgPayload[2];
                        labelTelemetreGauche.Text = "Gauche : " + robot.distanceTelemetreGauche;
                        labelTelemetreCentre.Text = "Centre : " + robot.distanceTelemetreCentre;
                        labelTelemetreDroit.Text = "Droit : " + robot.distanceTelemetreDroit;
                    }
                    break;

                case MsgFunction.Vitesses:
                    if (msgPayloadLength >= 2)
                    {
                        robot.vitesseGauche = (sbyte)msgPayload[0];   // sbyte : une vitesse peut être négative
                        robot.vitesseDroite = (sbyte)msgPayload[1];
                        labelVitesseGauche.Text = "Gauche : " + robot.vitesseGauche;
                        labelVitesseDroite.Text = "Droite : " + robot.vitesseDroite;
                    }
                    break;

                case MsgFunction.RobotState:
                    if (msgPayloadLength >= 5)
                    {
                        // l'instant est envoyé sur 4 octets, poids fort en premier : on les recolle
                        int instant = (((int)msgPayload[1]) << 24) + (((int)msgPayload[2]) << 16)
                                    + (((int)msgPayload[3]) << 8) + ((int)msgPayload[4]);
                        string nomEtat = ((StateRobot)msgPayload[0]).ToString();
                        robot.receivedText += "\nRobot State : " + nomEtat + " - " + instant + " ms";
                        labelEtatRobot.Text = "Etat : " + nomEtat;
                    }
                    break;

                default:
                    robot.receivedText += "\nMessage inconnu : 0x" + msgFunction.ToString("X4");
                    break;
            }
        }

        //*********************************************************************
        // Partie 3.2.3, version de l'énoncé avec la bibliothèque KeyboardHook du prof.
        // Elle marche même quand la fenêtre n'est PAS sélectionnée.
        // Pour l'activer :
        //   1. télécharger KeyboardHook.zip (lien dans l'énoncé page 27) et mettre KeyboardHook.dll dans le projet
        //   2. Explorateur de solutions > clic droit sur Dépendances > Ajouter une référence > Parcourir > KeyboardHook.dll
        //   3. enlever les // devant les lignes ci-dessous, et ajouter en haut du fichier le "using" de la bibliothèque
        //   4. à la fin du constructeur MainWindow(), ajouter :
        //        var _globalKeyboardHook = new GlobalKeyboardHook();
        //        _globalKeyboardHook.KeyPressed += _globalKeyboardHook_KeyPressed;
        //   5. supprimer PreviewKeyDown="Window_PreviewKeyDown" dans MainWindow.xaml (sinon chaque touche part 2 fois)
        //*********************************************************************
        //private void _globalKeyboardHook_KeyPressed(object? sender, KeyArgs e)
        //{
        //    if (robot.autoControlActivated == false)
        //    {
        //        switch (e.keyCode)
        //        {
        //            case KeyCode.LEFT:
        //                UartEncodeAndSendMessage(0x0051, 1, new byte[] { (byte)StateRobot.STATE_TOURNE_SUR_PLACE_GAUCHE });
        //                break;
        //            case KeyCode.RIGHT:
        //                UartEncodeAndSendMessage(0x0051, 1, new byte[] { (byte)StateRobot.STATE_TOURNE_SUR_PLACE_DROITE });
        //                break;
        //            case KeyCode.UP:
        //                UartEncodeAndSendMessage(0x0051, 1, new byte[] { (byte)StateRobot.STATE_AVANCE });
        //                break;
        //            case KeyCode.DOWN:
        //                UartEncodeAndSendMessage(0x0051, 1, new byte[] { (byte)StateRobot.STATE_ARRET });
        //                break;
        //            case KeyCode.PAGEDOWN:
        //                UartEncodeAndSendMessage(0x0051, 1, new byte[] { (byte)StateRobot.STATE_RECULE });
        //                break;
        //        }
        //    }
        //}
    }
}
