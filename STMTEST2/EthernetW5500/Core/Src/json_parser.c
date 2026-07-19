/*
 * json_parser.c
 *
 *  Created on: Feb 19, 2026
 *      Author: User
 */
#include "flash.h"
#include "cJSON.h"
#include "json_parser.h"
#include <string.h>
#include <stdio.h>


void JSON_to_DeviceConfig(const char *json, DeviceConfig *cfg)
{
	if(json == NULL || cfg == NULL)
	{
		printf("ERROR: JSON_to_DeviceConfig called with NULL\r\n");
		return;
	}

	cJSON *root = cJSON_Parse(json);
	if(!root)
	{
		printf("ERROR: JSON parse failed\r\n");
		return;
	}

	cJSON *item;

	#define COPY_STRING(field) \
	item = cJSON_GetObjectItem(root, #field); \
	if(cJSON_IsString(item)){ \
		strncpy(cfg->field, item->valuestring, MAX_STR_LEN-1); \
		cfg->field[MAX_STR_LEN-1] = 0; \
	}
	COPY_STRING(Host)
	COPY_STRING(Username)
	COPY_STRING(Password)
	COPY_STRING(Secret)
	COPY_STRING(Topic)

	item = cJSON_GetObjectItem(root, "Port");
	if(cJSON_IsNumber(item))
		cfg->Port = (uint16_t)item->valueint;
	cfg->magic = CONFIG_MAGIC;
	cJSON_Delete(root);
}
