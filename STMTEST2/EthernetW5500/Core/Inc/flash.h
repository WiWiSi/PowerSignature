/*
 * flash.h
 *
 *  Created on: Feb 19, 2026
 *      Author: User
 */

#ifndef INC_FLASH_H_
#define INC_FLASH_H_
#include "stm32f4xx_hal.h"

#define MAX_STR_LEN 64
#define CONFIG_MAGIC 0xDEADBEEF

typedef struct{
	uint32_t magic;
	char Host[MAX_STR_LEN];
	uint16_t Port;
	char Username[MAX_STR_LEN];
	char Password[MAX_STR_LEN];
	char Secret[MAX_STR_LEN];
	char Topic[MAX_STR_LEN];
} DeviceConfig;

#define FLASH_USER_START_ADDR 0x08060000
#define FLASH_CONF_SECTOR FLASH_SECTOR_7


HAL_StatusTypeDef Flash_Write_Config(DeviceConfig *cfg);
void Flash_Read_Config(DeviceConfig *cfg);
int Flash_Config_Valid(DeviceConfig *cfg);

#endif /* INC_FLASH_H_ */
