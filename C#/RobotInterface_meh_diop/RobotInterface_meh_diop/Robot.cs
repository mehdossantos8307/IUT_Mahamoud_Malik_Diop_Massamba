using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Text;

namespace RobotInterface_meh_diop
{
    // Une seule classe Robot : c'est la "boîte" où on range toutes les infos qui viennent du robot.
    public class Robot
    {
        public string receivedText = "";

        // Télémètres (en cm), remplis par le message 0x0030
        public float distanceTelemetreDroit;
        public float distanceTelemetreCentre;
        public float distanceTelemetreGauche;

        // Consignes de vitesse (en %), remplies par le message 0x0040
        public float vitesseGauche;
        public float vitesseDroite;

        // Partie 1.4 : la FIFO (file d'attente) des octets reçus sur le port série.
        // Le port série la REMPLIT (dans son propre thread), le timer d'affichage la VIDE.
        // On prend une ConcurrentQueue au lieu d'une Queue simple : c'est la même chose,
        // mais elle supporte sans bug d'être utilisée par 2 threads en même temps.
        public ConcurrentQueue<byte> byteListReceived;

        // Partie 3.2.2 : true = le robot se pilote tout seul, false = on le pilote au clavier
        public bool autoControlActivated = true;

        public Robot()
        {
            byteListReceived = new ConcurrentQueue<byte>();
        }
    }
}
