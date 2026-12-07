/*
 * File:   IO.c
 */

#include <xc.h>
#include "IO.h"

void InitIO()
{
    //****************************************************************************************************/
    // Declaration des pin Analogiques
    //****************************************************************************************************/
    ANSELA=0;             //Desactivation de toutes entree analogique
    ANSELB=0;             //Desactivation de toutes entree analogique
    ANSELD=0;             //Desactivation de toutes entree analogique
    ANSELC=0;             //Desactivation de toutes entree analogique
    ANSELE=0;             //Desactivation de toutes entree analogique
    ANSELG=0;             //Desactivation de toutes entree analogique

    // Configuration des sorties

    //******* LED ***************************
    _TRISH0 = 1; // c le bouton
    _TRISH1 = 1; // c le bouton
    _TRISH2 = 1; // c le bouton
    _TRISJ6 = 0;  // LED Blanche 1
    _TRISJ5 = 0; //LED Bleue 1
    _TRISJ4 = 0; // LED Orange 1 
    _TRISJ11 = 0; // LED Rouge 1 
    _TRISH10 = 0; // LED Verte 1 
    _TRISA0 = 0;  // LED Blanche 2
    _TRISA9 = 0; //LED Bleue 2
    _TRISK15 = 0; // LED Orange 2 
    _TRISA10 = 0; // LED Rouge 2 
    _TRISH3 = 0; // LED Verte 2
  
    
    
    _TRISJ10 = 0; // PWM EN
    

    
    //****** Moteurs ************************

    // Configuration des entrées
    

    /****************************************************************************************************/
    // Gestion des pin remappables
    /****************************************************************************************************/
    UnlockIO(); // On unlock les registres d'entrées/sorties, ainsi que les registres des PPS
    
    //Assignation des remappable pins

    // 2.2.1 : UART1 (liaison serie avec le PC)
    // !!! A VERIFIER sur le schema de cablage du dsPIC (question de l'enonce page 14) !!!
    // Valeurs utilisees habituellement sur la carte du robot : Rx sur RP24, Tx sur RP36.
    _U1RXR = 78;        // Remappe la RP24 sur l'entree Rx1
    _RP79R = 0b00001;   // Remappe la sortie Tx1 vers RP36
        
    LockIO(); // On lock les registres d'entrées/sorties, ainsi que les registres des PPS
}


void LockIO() {
    asm volatile ("mov #OSCCON,w1 \n"
                "mov #0x46, w2 \n"
                "mov #0x57, w3 \n"
                "mov.b w2,[w1] \n"
                "mov.b w3,[w1] \n"
                "bset OSCCON, #6":: : "w1", "w2", "w3");
}

void UnlockIO() {
    asm volatile ("mov #OSCCON,w1 \n"
                "mov #0x46, w2 \n"
                "mov #0x57, w3 \n"
                "mov.b w2,[w1] \n"
                "mov.b w3,[w1] \n"
                "bclr OSCCON, #6":: : "w1", "w2", "w3");
}
