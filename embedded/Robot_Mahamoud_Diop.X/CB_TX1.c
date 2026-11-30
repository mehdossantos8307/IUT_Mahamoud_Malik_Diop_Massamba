#include <xc.h>
#include <stdio.h>
#include <stdlib.h>
#include "CB_TX1.h"

// Buffer circulaire = un tableau qu'on parcourt "en rond".
//  - head (tete)  : la ou on ECRIT le prochain octet a envoyer
//  - tail (queue) : la ou on LIT le prochain octet a envoyer
//  - head == tail : le buffer est vide
// Quand un indice arrive au bout du tableau, il repart a 0 (d'ou le "circulaire").

#define CBTX1_BUFFER_SIZE 128

int cbTx1Head = 0;
int cbTx1Tail = 0;
unsigned char cbTx1Buffer[CBTX1_BUFFER_SIZE];
unsigned char isTransmitting = 0;

void SendMessage(unsigned char* message, int length) {
    int i = 0;
    if (CB_TX1_GetRemainingSize() > length) {
        // On peut ecrire le message
        for (i = 0; i < length; i++)
            CB_TX1_Add(message[i]);
        if (!CB_TX1_IsTranmitting())
            SendOne();   // l'UART dormait : on envoie le 1er octet, les suivants partiront par interruption
    }
}

void CB_TX1_Add(unsigned char value) {
    cbTx1Buffer[cbTx1Head] = value;
    cbTx1Head++;
    if (cbTx1Head >= CBTX1_BUFFER_SIZE)
        cbTx1Head = 0;   // retour au debut du tableau
}

unsigned char CB_TX1_Get(void) {
    unsigned char value = cbTx1Buffer[cbTx1Tail];
    cbTx1Tail++;
    if (cbTx1Tail >= CBTX1_BUFFER_SIZE)
        cbTx1Tail = 0;
    return value;
}

// Appelee automatiquement a chaque caractere parti : s'il en reste, on envoie le suivant
void __attribute__((interrupt, no_auto_psv)) _U1TXInterrupt(void) {
    IFS0bits.U1TXIF = 0; // clear TX interrupt flag
    if (cbTx1Tail != cbTx1Head) {
        SendOne();
    } else
        isTransmitting = 0;
}

void SendOne(void) {
    isTransmitting = 1;
    unsigned char value = CB_TX1_Get();
    U1TXREG = value; // Transmit one character
}

unsigned char CB_TX1_IsTranmitting(void) {
    return isTransmitting;
}

int CB_TX1_GetDataSize(void) {
    // return size of data stored in circular buffer
    int dataSize;
    if (cbTx1Head >= cbTx1Tail)
        dataSize = cbTx1Head - cbTx1Tail;
    else
        dataSize = CBTX1_BUFFER_SIZE - cbTx1Tail + cbTx1Head;   // head a deja fait le tour
    return dataSize;
}

int CB_TX1_GetRemainingSize(void) {
    // return size of remaining size in circular buffer
    int remainingSize;
    remainingSize = CBTX1_BUFFER_SIZE - CB_TX1_GetDataSize();
    return remainingSize;
}
