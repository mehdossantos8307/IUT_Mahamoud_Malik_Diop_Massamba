#ifndef UART_PROTOCOL_H
#define UART_PROTOCOL_H

// Numeros de fonction des messages (les MEMES que l'enum MsgFunction en C#)
#define MSG_TEXTE                0x0080
#define MSG_LED                  0x0020
#define MSG_TELEMETRES           0x0030
#define MSG_VITESSES             0x0040
#define MSG_ROBOT_STATE          0x0050
#define SET_ROBOT_STATE          0x0051
#define SET_ROBOT_MANUAL_CONTROL 0x0052

unsigned char UartCalculateChecksum(int msgFunction, int msgPayloadLength, unsigned char* msgPayload);
void UartEncodeAndSendMessage(int msgFunction, int msgPayloadLength, unsigned char* msgPayload);
void UartDecodeMessage(unsigned char c);
void UartProcessDecodedMessage(int function, int payloadLength, unsigned char* payload);

void SetRobotState(unsigned char state);
void SetRobotAutoControlState(unsigned char state);
extern volatile unsigned char autoControlActivated;

#endif /* UART_PROTOCOL_H */
