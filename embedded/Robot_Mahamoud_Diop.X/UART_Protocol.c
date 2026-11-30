#include <xc.h>
#include "UART_Protocol.h"
#include "CB_TX1.h"
#include "main.h"
#include "IO.h"
#include "PWM.h"

// Trame = 0xFE | fonction (2 octets) | taille payload (2 octets) | payload (n octets) | checksum (1 octet)
// C'est EXACTEMENT le meme format que dans MainWindow.xaml.cs, sinon le PC et le robot ne se comprennent pas.

#define TAILLE_MAX_PAYLOAD 128

// 1 = le robot evite les obstacles tout seul, 0 = c'est le PC qui le pilote
volatile unsigned char autoControlActivated = 1;

/****************************************************************************/
// ENCODAGE (3.2.1 Supervision)
/****************************************************************************/

unsigned char UartCalculateChecksum(int msgFunction, int msgPayloadLength, unsigned char* msgPayload) {
    // Checksum = OU EXCLUSIF (^) de tous les octets de la trame, sauf le checksum
    unsigned char checksum = 0;
    int i;
    checksum ^= 0xFE;
    checksum ^= (unsigned char) (msgFunction >> 8);
    checksum ^= (unsigned char) (msgFunction >> 0);
    checksum ^= (unsigned char) (msgPayloadLength >> 8);
    checksum ^= (unsigned char) (msgPayloadLength >> 0);
    for (i = 0; i < msgPayloadLength; i++)
        checksum ^= msgPayload[i];
    return checksum;
}

void UartEncodeAndSendMessage(int msgFunction, int msgPayloadLength, unsigned char* msgPayload) {
    unsigned char trame[6 + TAILLE_MAX_PAYLOAD];
    int pos = 0;
    int i;

    if (msgPayloadLength > TAILLE_MAX_PAYLOAD)
        return;   // trop long, on n'envoie rien

    trame[pos++] = 0xFE;
    trame[pos++] = (unsigned char) (msgFunction >> 8);
    trame[pos++] = (unsigned char) (msgFunction >> 0);
    trame[pos++] = (unsigned char) (msgPayloadLength >> 8);
    trame[pos++] = (unsigned char) (msgPayloadLength >> 0);
    for (i = 0; i < msgPayloadLength; i++)
        trame[pos++] = msgPayload[i];
    trame[pos++] = UartCalculateChecksum(msgFunction, msgPayloadLength, msgPayload);

    SendMessage(trame, pos);   // dans le buffer circulaire Tx : ne bloque pas
}

/****************************************************************************/
// DECODAGE (3.2.2 Pilotage) : meme machine a etats qu'en C#
/****************************************************************************/

#define RCV_WAITING             0
#define RCV_FUNCTION_MSB        1
#define RCV_FUNCTION_LSB        2
#define RCV_PAYLOAD_LENGTH_MSB  3
#define RCV_PAYLOAD_LENGTH_LSB  4
#define RCV_PAYLOAD             5
#define RCV_CHECKSUM            6

unsigned char rcvState = RCV_WAITING;
int msgDecodedFunction = 0;
int msgDecodedPayloadLength = 0;
unsigned char msgDecodedPayload[TAILLE_MAX_PAYLOAD];
int msgDecodedPayloadIndex = 0;

void UartDecodeMessage(unsigned char c) {
    // Fonction prenant en entree un octet et servant a reconstituer les trames
    switch (rcvState) {
        case RCV_WAITING:
            if (c == 0xFE)
                rcvState = RCV_FUNCTION_MSB;
            break;

        case RCV_FUNCTION_MSB:
            msgDecodedFunction = ((int) c) << 8;
            rcvState = RCV_FUNCTION_LSB;
            break;

        case RCV_FUNCTION_LSB:
            msgDecodedFunction += c;
            rcvState = RCV_PAYLOAD_LENGTH_MSB;
            break;

        case RCV_PAYLOAD_LENGTH_MSB:
            msgDecodedPayloadLength = ((int) c) << 8;
            rcvState = RCV_PAYLOAD_LENGTH_LSB;
            break;

        case RCV_PAYLOAD_LENGTH_LSB:
            msgDecodedPayloadLength += c;
            msgDecodedPayloadIndex = 0;
            if (msgDecodedPayloadLength > TAILLE_MAX_PAYLOAD)
                rcvState = RCV_WAITING;          // taille impossible : trame abimee
            else if (msgDecodedPayloadLength == 0)
                rcvState = RCV_CHECKSUM;
            else
                rcvState = RCV_PAYLOAD;
            break;

        case RCV_PAYLOAD:
            msgDecodedPayload[msgDecodedPayloadIndex++] = c;
            if (msgDecodedPayloadIndex >= msgDecodedPayloadLength)
                rcvState = RCV_CHECKSUM;
            break;

        case RCV_CHECKSUM:
            if (UartCalculateChecksum(msgDecodedFunction, msgDecodedPayloadLength, msgDecodedPayload) == c) {
                // Succes, on a un message valide
                UartProcessDecodedMessage(msgDecodedFunction, msgDecodedPayloadLength, msgDecodedPayload);
            }
            rcvState = RCV_WAITING;
            break;

        default:
            rcvState = RCV_WAITING;
            break;
    }
}

void UartProcessDecodedMessage(int function, int payloadLength, unsigned char* payload) {
    // Fonction appelee apres le decodage pour executer l'action correspondant au message recu
    switch (function) {
        case SET_ROBOT_STATE:
            if (payloadLength >= 1)
                SetRobotState(payload[0]);
            break;

        case SET_ROBOT_MANUAL_CONTROL:
            if (payloadLength >= 1)
                SetRobotAutoControlState(payload[0]);
            break;

        case MSG_TEXTE:
            // Le PC nous envoie du texte : on le lui renvoie, pour verifier que ca marche dans les 2 sens
            UartEncodeAndSendMessage(MSG_TEXTE, payloadLength, payload);
            break;

        default:
            break;
    }
}

/****************************************************************************/
// Fonctions correspondant aux messages
/****************************************************************************/

void SetRobotState(unsigned char state) {
    // Force la machine a etats dans un etat choisi par le PC (pilotage manuel)
    stateRobot = state;
}

void SetRobotAutoControlState(unsigned char state) {
    // 0 = mode manuel, 1 = mode automatique
    if (state == 0) {
        autoControlActivated = 0;
        stateRobot = STATE_ARRET;   // en passant en manuel, on commence par s'arreter
    } else {
        autoControlActivated = 1;
    }
}
