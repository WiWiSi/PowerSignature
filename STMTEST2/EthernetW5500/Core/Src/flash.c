/*
 * flash.c
 *
 *  Created on: Feb 19, 2026
 *      Author: User
 */
#include "flash.h"


HAL_StatusTypeDef Flash_Write_Config(DeviceConfig *cfg)
{
	HAL_StatusTypeDef status;
	HAL_FLASH_Unlock();
	FLASH_EraseInitTypeDef eraseInitStruct;
	uint32_t pageError;

	eraseInitStruct.TypeErase = FLASH_TYPEERASE_SECTORS;
	eraseInitStruct.VoltageRange = FLASH_VOLTAGE_RANGE_3;
	eraseInitStruct.Sector = FLASH_CONF_SECTOR;
	eraseInitStruct.NbSectors = 1;

	 status = HAL_FLASHEx_Erase(&eraseInitStruct, &pageError);
	    if (status != HAL_OK)
	    	return status;

	 uint32_t *pData = (uint32_t*)cfg;
	 uint32_t *pFlash = (uint32_t*)FLASH_USER_START_ADDR;

	 for(uint32_t i=0; i< sizeof(DeviceConfig)/4; i++){
		 status = HAL_FLASH_Program(FLASH_TYPEPROGRAM_WORD, (uint32_t)&pFlash[i], pData[i]);
		 if(status != HAL_OK){
			 HAL_FLASH_Lock();
			 return status;
		 }
	 }
	 HAL_FLASH_Lock();
	 return HAL_OK;
}
void Flash_Read_Config(DeviceConfig *cfg)
{
	uint32_t *pData = (uint32_t*)FLASH_USER_START_ADDR;
	uint32_t *pCfg = (uint32_t*)cfg;


	for(uint32_t i=0; i < sizeof(DeviceConfig)/4; i++){
		pCfg[i] = pData[i];
	}

}

int Flash_Config_Valid(DeviceConfig *cfg)
{
	if(cfg->magic != CONFIG_MAGIC)
		return 0;
	if (cfg->Host[0] == 0) return 0;
	if (cfg->Username[0] == 0) return 0;
	if (cfg->Password[0] == 0) return 0;
	if (cfg->Port == 0 || cfg->Port > 65535) return 0;
	return 1;
}

