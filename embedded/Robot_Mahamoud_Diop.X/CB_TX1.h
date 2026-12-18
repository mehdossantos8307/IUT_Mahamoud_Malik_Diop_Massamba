#ifndef CB_TX1_H
#define CB_TX1_H

void CB_TX1_Add(unsigned char value);
unsigned char CB_TX1_Get(void);
unsigned char CB_TX1_IsTranmitting(void);
int CB_TX1_GetDataSize(void);
int CB_TX1_GetRemainingSize(void);
void SendMessage(unsigned char* message, int length);
void SendOne(void);

#endif /* CB_TX1_H */
