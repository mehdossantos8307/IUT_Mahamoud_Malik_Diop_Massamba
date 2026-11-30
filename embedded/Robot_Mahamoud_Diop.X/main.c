
#include <stdio.h>
#include <stdlib.h>
#include <xc.h>
#include "ChipConfig.h"
#include "timer.h"
#include "IO.h"
#include "PWM.h"
#include "robot.h"
#include "ADC.h"
#include "main.h"
#include "UART.h"
#include "CB_TX1.h"
#include "CB_RX1.h"
#include "UART_Protocol.h"


float distance0 = 0;
float distance1 = 0;
float distance2 = 0;
float distance3 = 0;
float distance4 = 0;

static uint8_t old1 = 0;
static uint8_t old2 = 0;
static uint8_t old3 = 0;
unsigned int ADCValue0 = 0;
unsigned int ADCValue1 = 0;
unsigned int ADCValue2 = 0;
unsigned int ADCValue3 = 0;
unsigned int ADCValue4 = 0;

volatile unsigned char stateRobot;
unsigned char nextStateRobot = 0;






// 3.2.1 : supervision des etapes (message 0x0050).
// La machine a etats tourne dans l'interruption du Timer4 : on n'y envoie rien directement
// (sinon 2 envois pourraient se melanger dans le buffer Tx). On note juste l'etape et l'instant,
// et c'est la boucle du main qui envoie le message.
volatile unsigned char etapeAEnvoyer = 0;
volatile unsigned char etapeNumero = 0;
volatile unsigned long etapeInstant = 0;

void SendRobotState(void) {
    etapeNumero = stateRobot;
    etapeInstant = timestamp;
    etapeAEnvoyer = 1;
}

void SetNextRobotStateInAutomaticMode() {
    unsigned char positionObstacle = PAS_D_OBSTACLE;

     if (robotState.distanceTelemetreDroit < 30 &&
            robotState.distanceTelemetreCentre > 20 &&
            robotState.distanceTelemetreGauche > 30)
        positionObstacle = OBSTACLE_A_DROITE;
    else if (robotState.distanceTelemetreDroit > 30 &&
            robotState.distanceTelemetreCentre > 20 &&
            robotState.distanceTelemetreGauche < 30)
        positionObstacle = OBSTACLE_A_GAUCHE;
    else if (robotState.distanceTelemetreCentre < 35)
        positionObstacle = OBSTACLE_EN_FACE;
    else if (robotState.distanceTelemetreExtremeGauche < 10)
        positionObstacle = FROLEMENT_A_GAUCHE;
    else if (robotState.distanceTelemetreExtremeDroite < 10)
        positionObstacle = FROLEMENT_A_DROITE;
    else positionObstacle = PAS_D_OBSTACLE;

    if (positionObstacle == PAS_D_OBSTACLE)
        nextStateRobot = STATE_AVANCE;
    else if (positionObstacle == OBSTACLE_A_DROITE)
        nextStateRobot = STATE_TOURNE_GAUCHE;
    else if (positionObstacle == OBSTACLE_A_GAUCHE)
        nextStateRobot = STATE_TOURNE_DROITE;
    else if (positionObstacle == OBSTACLE_EN_FACE)
        nextStateRobot = STATE_TOURNE_SUR_PLACE_GAUCHE;
    else if (positionObstacle == FROLEMENT_A_GAUCHE)
        nextStateRobot = STATE_FROLEMENT_GAUCHE;
    else if (positionObstacle == FROLEMENT_A_DROITE)
        nextStateRobot = STATE_FROLEMENT_DROITE;
   


    if (nextStateRobot != stateRobot - 1)
        stateRobot = nextStateRobot;
\
}

// Un octet va de 0 a 255 : on "coince" la distance dans cet intervalle avant de l'envoyer
unsigned char DistanceEnOctet(float distance) {
    if (distance < 0) return 0;
    if (distance > 255) return 255;
    return (unsigned char) distance;
}

void OperatingSystemLoop(void) {

    switch (stateRobot) {

        case STATE_ATTENTE:
            timestamp = 0;
            PWMSetSpeedConsigne(MOTEUR_DROITE, 0);
            PWMSetSpeedConsigne(MOTEUR_GAUCHE, 0);
            SendRobotState();
            stateRobot = STATE_ATTENTE_EN_COURS;
            break;

        case STATE_ATTENTE_EN_COURS:
            if (timestamp > 1000 && autoControlActivated)
                stateRobot = STATE_AVANCE;
            break;

        case STATE_AVANCE:
            PWMSetSpeedConsigne(MOTEUR_DROITE, 25);
            PWMSetSpeedConsigne(MOTEUR_GAUCHE, 25);
            SendRobotState();
            stateRobot = STATE_AVANCE_EN_COURS;
            break;

        case STATE_AVANCE_EN_COURS:
            if (autoControlActivated)
                SetNextRobotStateInAutomaticMode();
            break;

        case STATE_TOURNE_GAUCHE:
            PWMSetSpeedConsigne(MOTEUR_DROITE, 17);
            PWMSetSpeedConsigne(MOTEUR_GAUCHE, 0);
            SendRobotState();
            stateRobot = STATE_TOURNE_GAUCHE_EN_COURS;
            break;

        case STATE_TOURNE_GAUCHE_EN_COURS:
            if (autoControlActivated)
                SetNextRobotStateInAutomaticMode();
            break;

        case STATE_TOURNE_DROITE:
            PWMSetSpeedConsigne(MOTEUR_DROITE, 0);
            PWMSetSpeedConsigne(MOTEUR_GAUCHE, 17);
            SendRobotState();
            stateRobot = STATE_TOURNE_DROITE_EN_COURS;
            break;

        case STATE_TOURNE_DROITE_EN_COURS:
            if (autoControlActivated)
                SetNextRobotStateInAutomaticMode();
            break;

        case STATE_TOURNE_SUR_PLACE_GAUCHE:
            PWMSetSpeedConsigne(MOTEUR_DROITE, 12);
            PWMSetSpeedConsigne(MOTEUR_GAUCHE, -12);
            SendRobotState();
            stateRobot = STATE_TOURNE_SUR_PLACE_GAUCHE_EN_COURS;
            break;

        case STATE_TOURNE_SUR_PLACE_GAUCHE_EN_COURS:
            if (autoControlActivated)
                SetNextRobotStateInAutomaticMode();
            break;

        case STATE_FROLEMENT_GAUCHE:
            PWMSetSpeedConsigne(MOTEUR_DROITE, 0);
            PWMSetSpeedConsigne(MOTEUR_GAUCHE, 12);
            SendRobotState();
            stateRobot = STATE_FROLEMENT_GAUCHE_EN_COURS;
            break;

        case STATE_FROLEMENT_GAUCHE_EN_COURS:
            if (autoControlActivated)
                SetNextRobotStateInAutomaticMode();
            break;

        case STATE_FROLEMENT_DROITE:
            PWMSetSpeedConsigne(MOTEUR_DROITE, 12);
            PWMSetSpeedConsigne(MOTEUR_GAUCHE, 0);
            SendRobotState();
            stateRobot = STATE_FROLEMENT_DROITE_EN_COURS;
            break;

        case STATE_FROLEMENT_DROITE_EN_COURS:
            if (autoControlActivated)
                SetNextRobotStateInAutomaticMode();
            break;

        // 3.2.2 : etats utilises par le pilotage manuel (fleches du clavier)
        case STATE_TOURNE_SUR_PLACE_DROITE:
            PWMSetSpeedConsigne(MOTEUR_DROITE, -12);
            PWMSetSpeedConsigne(MOTEUR_GAUCHE, 12);
            SendRobotState();
            stateRobot = STATE_TOURNE_SUR_PLACE_DROITE_EN_COURS;
            break;

        case STATE_TOURNE_SUR_PLACE_DROITE_EN_COURS:
            if (autoControlActivated)
                SetNextRobotStateInAutomaticMode();
            break;

        case STATE_ARRET:
            PWMSetSpeedConsigne(MOTEUR_DROITE, 0);
            PWMSetSpeedConsigne(MOTEUR_GAUCHE, 0);
            SendRobotState();
            stateRobot = STATE_ARRET_EN_COURS;
            break;

        case STATE_ARRET_EN_COURS:
            if (autoControlActivated)
                SetNextRobotStateInAutomaticMode();
            break;

        case STATE_RECULE:
            PWMSetSpeedConsigne(MOTEUR_DROITE, -15);
            PWMSetSpeedConsigne(MOTEUR_GAUCHE, -15);
            SendRobotState();
            stateRobot = STATE_RECULE_EN_COURS;
            break;

        case STATE_RECULE_EN_COURS:
            if (autoControlActivated)
                SetNextRobotStateInAutomaticMode();
            break;

        default:
            stateRobot = STATE_ATTENTE;
            break;
    }
}





int main(void) {

    InitOscillator();
    InitIO();
    InitADC1();
    InitTimer23();
    InitTimer1();
    InitUART();
    

    PWM_EN = 1;
    PWMUpdateSpeed();

    LED_ORANGE_1 = 1;
    LED_ROUGE_1 = 1;
    LED_VERTE_1 = 1;
    LED_BLANCHE_2 = 1;
    LED_BLEUE_2 = 1;
    LED_ORANGE_2 = 1;
    LED_ROUGE_2 = 1;
    LED_VERTE_2 = 1;

    stateRobot = STATE_ATTENTE;

    while (1) {
       
        while (timestamp < 60000){
            
            if (!SW1 && old1 || !SW2 && old2 || !SW3 && old3){
            InitPWM();
            InitTimer4();
        } 
            
        
       
            
        // 3.2.2 : chaque octet arrive du PC passe dans le decodeur de trames
        while (CB_RX1_IsDataAvailable())
            UartDecodeMessage(CB_RX1_Get());

        // 3.2.1 : envoi de l'etape signalee par la machine a etats (message 0x0050, 5 octets)
        if (etapeAEnvoyer) {
            unsigned char payloadEtape[5];
            etapeAEnvoyer = 0;
            payloadEtape[0] = etapeNumero;
            payloadEtape[1] = (unsigned char) (etapeInstant >> 24);
            payloadEtape[2] = (unsigned char) (etapeInstant >> 16);
            payloadEtape[3] = (unsigned char) (etapeInstant >> 8);
            payloadEtape[4] = (unsigned char) (etapeInstant >> 0);
            UartEncodeAndSendMessage(MSG_ROBOT_STATE, 5, payloadEtape);
        }

        old1=SW1;
        old2=SW2;
        old3=SW3;
            
        
       

        if (ADCIsConversionFinished() == 1) {

            ADCClearConversionFinishedFlag();

            unsigned int *result = ADCGetResult();

            float volts;

            volts = ((float)result[0]) * 3.3 / 4096;
            robotState.distanceTelemetreExtremeGauche = 34 / volts - 5;

            volts = ((float)result[1]) * 3.3 / 4096;
            robotState.distanceTelemetreGauche = 34 / volts - 5;

            volts = ((float)result[2]) * 3.3 / 4096;
            robotState.distanceTelemetreCentre = 34 / volts - 5;

            volts = ((float)result[3]) * 3.3 / 4096;
            robotState.distanceTelemetreDroit = 34 / volts - 5;

            volts = ((float)result[4]) * 3.3 / 4096;
            robotState.distanceTelemetreExtremeDroite = 34 / volts - 5;

            // 3.2.1 : envoi des distances au PC (message 0x0030, 3 octets : gauche - centre - droit)
            unsigned char payloadTelemetres[3];
            payloadTelemetres[0] = DistanceEnOctet(robotState.distanceTelemetreGauche);
            payloadTelemetres[1] = DistanceEnOctet(robotState.distanceTelemetreCentre);
            payloadTelemetres[2] = DistanceEnOctet(robotState.distanceTelemetreDroit);
            UartEncodeAndSendMessage(MSG_TELEMETRES, 3, payloadTelemetres);


            if (robotState.distanceTelemetreDroit > 30)
                LED_ROUGE_1 = 0;
            else
                LED_ROUGE_1 = 1;

            if (robotState.distanceTelemetreCentre > 30)
                LED_ORANGE_1 = 0;
            else
                LED_ORANGE_1 = 1;

            if (robotState.distanceTelemetreGauche > 30)
                LED_BLEUE_1 = 0;
            else
                LED_BLEUE_1 = 1;

            if (robotState.distanceTelemetreExtremeGauche > 30)
                LED_BLANCHE_1 = 0;
            else
                LED_BLANCHE_1 = 1;

            if (robotState.distanceTelemetreExtremeDroite > 30)
                LED_VERTE_1 = 0;
            else
                LED_VERTE_1 = 1;
        }
        }
        break;
    }
}
