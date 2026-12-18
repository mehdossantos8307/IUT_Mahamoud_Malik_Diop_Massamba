using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Text;

namespace RobotInterface_meh_diop
{
    public class Robot
    {
        //public float distanceTelemetreDroit;
       // public float distanceTelemetreCentre;
       //public float distanceTelemetreGauche;
        public ConcurrentQueue<byte>
            byteListReceived;

        public Robot()
        {
            byteListReceived = new
             ConcurrentQueue<byte>();


        }
    }
}
