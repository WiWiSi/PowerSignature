/*
 * mqtt.h
 *
 *  Created on: Feb 20, 2026
 *      Author: User
 */

#ifndef INC_MQTT_H_
#define INC_MQTT_H_

#include "flash.h"
#include <stdint.h>
#define MAX_STR_LEN 64
typedef struct
{
	char Host[MAX_STR_LEN];
	uint16_t Port;
	char ClientId[MAX_STR_LEN];
	char Username[MAX_STR_LEN];
	char Password[MAX_STR_LEN];
	char Topic[MAX_STR_LEN];
} MQTT_Config;

static int parse_ip(const char *str, uint8_t *ip);
int mqtt_init(MQTT_Config *cfg);
int mqtt_tcp_connect(void);
int mqtt_connect(void);
int mqtt_publish(const char *payload);
int mqtt_ping(void);
void mqtt_keepalive_tick(void);
//#define MQTT_SOCKET 1
//#define MQTT_BUF_SZ 512
//
//int MQTT_Start(DeviceConfig *cfg);                  // Подключение к брокеру
//int MQTT_Publish(DeviceConfig *cfg, const char *payload); // Публикация
//void MQTT_Stop(void);                               // Отключение


#endif /* INC_MQTT_H_ */
