/*
 * mqtt.c
 *
 *  Created on: Feb 20, 2026
 *      Author: User
 */

#include "mqtt.h"
#include "socket.h"
#include "MQTTPacket.h"
#include <string.h>
#include <stdio.h>
#include <stdlib.h>

#define MQTT_SOCKET 1
#define MQTT_BUF_SZ 512

static uint8_t mqtt_tx_buf[MQTT_BUF_SZ];
static uint8_t mqtt_rx_buf[MQTT_BUF_SZ];

static MQTT_Config *mqtt_cfg = NULL;

int mqtt_init(MQTT_Config *cfg)
{
	mqtt_cfg = cfg;
	return 0;
}
static int mqtt_is_tcp_up(void)
{
    return (getSn_SR(MQTT_SOCKET) == SOCK_ESTABLISHED);
}
static int parse_ip(const char *str, uint8_t *ip)
{
    int part = 0;
    int value = 0;

    while(*str)
    {
        if(*str == '.')
        {
            ip[part++] = value;
            value = 0;
        }
        else if(*str >= '0' && *str <= '9')
        {
            value = value * 10 + (*str - '0');
        }
        else
        {
            return 0; // ошибка формата
        }

        str++;
    }

    ip[part] = value;

    return (part == 3);
}


int mqtt_tcp_connect(void)
{

	if(!mqtt_cfg) return -1;

	uint8_t ip[4];
//	int a, b, c, d;
//	int count = sscanf(mqtt_cfg->Host, "%d.%d.%d.%d",
//			&a, &b, &c, &d);
//
//	if(count == 4)
//	{
//		ip[0] = (uint8_t)a;
//		ip[1] = (uint8_t)b;
//		ip[2] = (uint8_t)c;
//		ip[3] = (uint8_t)d;
//	}

	if(!parse_ip(mqtt_cfg->Host, ip))
	{
		printf("IP parse ERROR\r\n");
		return -2;
	}

	printf("Parsed IP: %d.%d.%d.%d\r\n", ip[0], ip[1], ip[2], ip[3]);

    close(MQTT_SOCKET);
    socket(MQTT_SOCKET, Sn_MR_TCP, 0, 0);

    while(getSn_SR(MQTT_SOCKET) != SOCK_INIT);

    int rc = connect(MQTT_SOCKET, ip, mqtt_cfg->Port);
    printf("connect() rc = %d\r\n", rc);

    return rc;
}

int mqtt_connect(void)
{
	if(!mqtt_cfg) return -1;

    MQTTPacket_connectData data = MQTTPacket_connectData_initializer;

    data.clientID.cstring = mqtt_cfg->ClientId;
    data.username.cstring = mqtt_cfg->Username;
    data.password.cstring = mqtt_cfg->Password;
    data.keepAliveInterval = 60;
    data.cleansession = 1;

    int len = MQTTSerialize_connect(mqtt_tx_buf, MQTT_BUF_SZ, &data);

    send(MQTT_SOCKET, mqtt_tx_buf, len);
    int received = recv(MQTT_SOCKET, mqtt_rx_buf, MQTT_BUF_SZ);

    unsigned char sessionPresent;
    unsigned char connack_rc;

    MQTTDeserialize_connack(
        &sessionPresent,
        &connack_rc,
        mqtt_rx_buf,
        received);

    printf("MQTT CONNACK rc: %d\r\n", connack_rc);

    return connack_rc;
}

int mqtt_publish(const char *payload)
{

	if(!mqtt_cfg) return -1;
	 if(!mqtt_is_tcp_up())
	        return -10; // TCP не поднят
    MQTTString topicString = MQTTString_initializer;
    topicString.cstring = mqtt_cfg->Topic;

    int len = MQTTSerialize_publish(
        mqtt_tx_buf,
        MQTT_BUF_SZ,
        0,
        0,
        0,
        0,
        topicString,
        (uint8_t*)payload,
        strlen(payload)
    );

    int s = send(MQTT_SOCKET, mqtt_tx_buf, len);
    printf("PUBLISH sent bytes = %d\r\n", s);

    return s;
}

int mqtt_ping(void)
{
    if(!mqtt_cfg) return -1;
    if(!mqtt_is_tcp_up()) return -10;

    int len = MQTTSerialize_pingreq(mqtt_tx_buf, MQTT_BUF_SZ);
    int s = send(MQTT_SOCKET, mqtt_tx_buf, len);
    if (s <= 0) return -20;

    // Прочитать ответ, если он пришёл (PINGRESP 0xD0 0x00),
    // чтобы не забивался RX буфер.
    uint16_t rx = getSn_RX_RSR(MQTT_SOCKET);
    if (rx > 0)
    {
        if (rx > MQTT_BUF_SZ) rx = MQTT_BUF_SZ;
        (void)recv(MQTT_SOCKET, mqtt_rx_buf, rx);
    }

    return s;
}

#define PING_PERIOD_MS 30000U
static uint32_t g_last_ping_ms = 0;

void mqtt_keepalive_tick(void)
{
    uint32_t now = HAL_GetTick();
    if (now - g_last_ping_ms < PING_PERIOD_MS) return;
    g_last_ping_ms = now;

    int rc = mqtt_ping();
    if (rc < 0)
    {
        printf("PING failed rc=%d\r\n", rc);
        // тут можно НЕ реконнектиться сразу, чтобы не уйти в connect-шторм
        // реконнект лучше делать снаружи (в main) раз в N секунд
    }
}
