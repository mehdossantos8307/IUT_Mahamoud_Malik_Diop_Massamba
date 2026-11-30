/* 
 * File:   main.h
 * Author: E306_PC1
 *
 * Created on 21 septembre 2026, 13:09
 */

#ifndef MAIN_H
#define MAIN_H

#define FCY 60000000

void OperatingSystemLoop(void);
void SetNextRobotStateInAutomaticMode(void);
extern volatile unsigned char stateRobot;   // volatile : modifiee dans une interruption ET dans le main
void SendRobotState(void);

#define STATE_ATTENTE 0
#define STATE_ATTENTE_EN_COURS 1
#define STATE_AVANCE 2
#define STATE_AVANCE_EN_COURS 3
#define STATE_TOURNE_GAUCHE 4
#define STATE_TOURNE_GAUCHE_EN_COURS 5
#define STATE_TOURNE_DROITE 6
#define STATE_TOURNE_DROITE_EN_COURS 7
#define STATE_TOURNE_SUR_PLACE_GAUCHE 8
#define STATE_TOURNE_SUR_PLACE_GAUCHE_EN_COURS 9
#define STATE_TOURNE_SUR_PLACE_DROITE 10
#define STATE_TOURNE_SUR_PLACE_DROITE_EN_COURS 11
#define STATE_ARRET 12
#define STATE_ARRET_EN_COURS 13
#define STATE_RECULE 14
#define STATE_RECULE_EN_COURS 15
#define STATE_FROLEMENT_GAUCHE 16
#define STATE_FROLEMENT_GAUCHE_EN_COURS 17
#define STATE_FROLEMENT_DROITE 18
#define STATE_FROLEMENT_DROITE_EN_COURS 19



#define PAS_D_OBSTACLE 0
#define OBSTACLE_A_GAUCHE 1
#define OBSTACLE_A_DROITE 2
#define OBSTACLE_EN_FACE 3
#define FROLEMENT_A_GAUCHE 4
#define FROLEMENT_A_DROITE 5

#endif	/* MAIN_H */

