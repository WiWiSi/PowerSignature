/*
 * debug_uart.c
 *
 *  Created on: Feb 19, 2026
 *      Author: User
 */
#include "stm32f4xx_hal.h"
#include <stdio.h>
extern UART_HandleTypeDef huart2;
#define DEBUG_UART &huart2

int _write(int file, char *ptr, int len){
	  HAL_UART_Transmit(DEBUG_UART, (uint8_t*)ptr, len, HAL_MAX_DELAY);
	  return len;
 }

