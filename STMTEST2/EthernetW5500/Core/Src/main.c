/* USER CODE BEGIN Header */
/**
  ******************************************************************************
  * @file           : main.c
  * @brief          : Main program body
  ******************************************************************************
  * @attention
  *
  * Copyright (c) 2025 STMicroelectronics.
  * All rights reserved.
  *
  * This software is licensed under terms that can be found in the LICENSE file
  * in the root directory of this software component.
  * If no LICENSE file comes with this software, it is provided AS-IS.
  *
  ******************************************************************************
  */
/* USER CODE END Header */
/* Includes ------------------------------------------------------------------*/
#include "main.h"

/* Private includes ----------------------------------------------------------*/
/* USER CODE BEGIN Includes */
#include "wizchip_conf.h"
#include "socket.h"
#include <stdio.h>
#include "wizchip_conf.c"
#include "socket.c"
#include "w5500/w5500.h"
#include "w5500/w5500.c"
#include "DHCP/dhcp.h"
#include "DNS/dns.h"
#include "mqtt.h"
#include <string.h>
#include "MQTTPacket.h"
#include "flash.h"
#include "json_parser.h"
#include <math.h>
/* USER CODE END Includes */

/* Private typedef -----------------------------------------------------------*/
/* USER CODE BEGIN PTD */

/* USER CODE END PTD */

/* Private define ------------------------------------------------------------*/
/* USER CODE BEGIN PD */
#define W5500_CS_GPIO_Port GPIOA
#define W5500_CS_Pin	GPIO_PIN_12
#define W5500_RST_GPIO_Port GPIOA
#define W5500_RST_Pin	GPIO_PIN_11

#define DEBUG_UART &huart2


#define LOG_STEP(fmt, ...)  printf("[STEP] " fmt "\r\n", ##__VA_ARGS__)
#define LOG_INFO(fmt, ...)  printf("[INFO] " fmt "\r\n", ##__VA_ARGS__)
#define LOG_WARN(fmt, ...)  printf("[WARN] " fmt "\r\n", ##__VA_ARGS__)
#define LOG_ERROR(fmt, ...) printf("[ERROR] " fmt "\r\n", ##__VA_ARGS__)

#define TCP_SOCKET   0
#define TCP_PORT     5000

#define OFF_TIMEOUT_MS   10000U   // 10 секунд без изменений => OFF
#define EPS_V            0.025f   // 10 мВ: порог "изменилось"
#define PUBLISH_PERIOD_MS 1000U   // раз в секунду отправляем, когда ON
// Настройки
#define WINDOW_SIZE      50
#define VIRTUAL_GROUND_V    1.65f
#define ON_RMS_THRESHOLD    0.03f   // May need retuning experimentally after raising sample rate to 1 kHz
#define OFF_RMS_THRESHOLD   0.025f  // May need retuning experimentally after raising sample rate to 1 kHz
#define ON_WINDOWS_REQUIRED 3U
#define OFF_WINDOWS_REQUIRED 3U
#define SAMPLE_PERIOD_MS    1
#define SAMPLE_RATE_HZ      1000
#define DEV_ADC_ONLY        0

// Режим SCUM
//#define TEST_BUTTON_Pin GPIO_PIN_13
//#define TEST_BUTTON_GPIO_Port GPIOC

#define BUTTON_DEBOUNCE_MS           250U
#define TWO_PI                       6.28318530718f



//#define EPS_V            0.02f
//#define OFF_TIMEOUT_MS   3000


//#define MQTT_BUF_SZ 512
/* USER CODE END PD */

/* Private macro -------------------------------------------------------------*/
/* USER CODE BEGIN PM */

/* USER CODE END PM */

/* Private variables ---------------------------------------------------------*/
ADC_HandleTypeDef hadc1;

SPI_HandleTypeDef hspi1;

UART_HandleTypeDef huart2;

/* USER CODE BEGIN PV */

static uint8_t g_synthetic_active = 0;
static uint8_t g_adc_listen_active = 0;

static uint32_t g_synthetic_start_ms = 0;

static GPIO_PinState g_last_button_state = GPIO_PIN_SET;
static uint32_t g_last_button_change_ms = 0;

/* USER CODE END PV */

/* Private function prototypes -----------------------------------------------*/
void SystemClock_Config(void);
static void MX_GPIO_Init(void);
static void MX_SPI1_Init(void);
static void MX_USART2_UART_Init(void);
static void MX_ADC1_Init(void);
static int ReadOneSample(float *out_v);
/* USER CODE BEGIN PFP */

void cs_sel() {
 HAL_GPIO_WritePin(W5500_CS_GPIO_Port, W5500_CS_Pin, GPIO_PIN_RESET); // CS НИЗКИЙ
}
void cs_desel() {
 HAL_GPIO_WritePin(W5500_CS_GPIO_Port, W5500_CS_Pin, GPIO_PIN_SET); // CS ВЫСОКИЙ
}

uint8_t spi_rb(void) {
    uint8_t dummy = 0xFF;
    uint8_t recv;
    HAL_SPI_TransmitReceive(&hspi1, &dummy, &recv, 1, HAL_MAX_DELAY);
    return recv;
}

void spi_wb(uint8_t b) {
    uint8_t dummy;
    HAL_SPI_TransmitReceive(&hspi1, &b, &dummy, 1, HAL_MAX_DELAY);
}

void spi_rb_burst(uint8_t *buf, uint16_t len) {
    for(uint16_t i=0; i<len; i++) {
        buf[i] = spi_rb();
    }
}

void spi_wb_burst(uint8_t *buf, uint16_t len) {
    for(uint16_t i=0; i<len; i++) {
        spi_wb(buf[i]);
    }
}
uint8_t Check_Link(void)
{
	return (wizphy_getphylink() == PHY_LINK_ON);
}

int http_get_param(
    uint8_t sock,
    uint8_t *server_ip,
    uint16_t port,
    const char *param,
    char *response,
    uint16_t response_len
)
{
    char request[256];
    int len;
    int8_t result;

       LOG_STEP("Provision HTTP request started");
       LOG_INFO("Provision endpoint: /api/provision/%s", param);
       LOG_INFO("Provision server: %d.%d.%d.%d:%d",
                server_ip[0], server_ip[1], server_ip[2], server_ip[3], port);

       result = socket(sock, Sn_MR_TCP, 0, 0);
       if (result < 0)
       {
           LOG_ERROR("Socket open failed, code=%d", result);
           return -1;
       }

       result = connect(sock, server_ip, port);
       if (result != SOCK_OK)
       {
           LOG_ERROR("Connection to provision server failed, code=%d", result);
           close(sock);
           return -1;
       }

       LOG_INFO("Connected to provision server");
//    socket(sock, Sn_MR_TCP, 0, 0);
//    connect(sock, server_ip, port);

    sprintf(request,
        "GET /api/provision/%s HTTP/1.1\r\n"
        "Host: %d.%d.%d.%d:%d\r\n"
        "Connection: close\r\n\r\n",
        param,
        server_ip[0], server_ip[1], server_ip[2], server_ip[3], port
    );

//    send(sock, (uint8_t*)request, strlen(request));
//
//    len = recv(sock, (uint8_t*)response, response_len - 1);
//    response[len] = 0;
//
//    disconnect(sock);
//    close(sock);
//
//    return 0;
    result = send(sock, (uint8_t*)request, strlen(request));
       if (result < 0)
       {
           LOG_ERROR("Provision request send failed, code=%d", result);
           disconnect(sock);
           close(sock);
           return -1;
       }

       LOG_INFO("Provision request sent");

       len = recv(sock, (uint8_t*)response, response_len - 1);
       if (len <= 0)
       {
           LOG_ERROR("Provision response not received, code=%d", len);
           disconnect(sock);
           close(sock);
           return -1;
       }

       response[len] = 0;
       LOG_INFO("Provision response received, length=%d", len);

       disconnect(sock);
       close(sock);

       return 0;
}

typedef enum { ST_OFF = 0, ST_ON = 1 } run_state_t;

static run_state_t g_state = ST_OFF;
static float g_last_v = 0.0f;
static uint32_t g_last_change_time = 0;

typedef struct
{
    float min_v;
    float max_v;
    float avg_v;
    float rms_v;
} adc_window_stats_t;

// Буфер окна
static float g_samples[WINDOW_SIZE];
static uint16_t g_sample_index = 0;
static uint32_t g_window_start_ts = 0;
static uint32_t g_last_sample_ms = 0;
static uint8_t g_on_candidate_windows = 0;
static uint8_t g_off_candidate_windows = 0;

static float AdcToVolts(uint32_t adc)
{
    // Если V = 3.3V и 12-bit ADC
    return ((float)adc * 3.3f) / 4095.0f;
}

extern ADC_HandleTypeDef hadc1;

static float CalculateWindowRms(const float *samples, uint16_t count)
{
    if (count == 0)
        return 0.0f;

    float sum_v = 0.0f;
    float sum_sq = 0.0f;

    for (uint16_t i = 0; i < count; i++)
    {
        sum_v += samples[i];
    }

    float avg_v = sum_v / count;

    for (uint16_t i = 0; i < count; i++)
    {
        float x = samples[i] - avg_v;
        sum_sq += x * x;
    }

    return sqrtf(sum_sq / count);
}

static void CalculateWindowStats(const float *samples, uint16_t count, adc_window_stats_t *stats)
{
    if ((count == 0) || (stats == NULL))
        return;

    float min_v = samples[0];
    float max_v = samples[0];
    float sum_v = 0.0f;

    for (uint16_t i = 0; i < count; i++)
    {
        float v = samples[i];

        if (v < min_v)
            min_v = v;

        if (v > max_v)
            max_v = v;

        sum_v += v;
    }

    stats->min_v = min_v;
    stats->max_v = max_v;
    stats->avg_v = sum_v / count;
    stats->rms_v = CalculateWindowRms(samples, count);
}

static uint8_t UpdateLoadStateFromRms(float avg_v, float rms)
{
    printf("ADC AVG=%.5f | RMS_AC=%.5f | ON_THR=%.5f | OFF_THR=%.5f | on_seq=%u/%u | off_seq=%u/%u | state=%s\r\n",
           avg_v,
           rms,
           ON_RMS_THRESHOLD,
           OFF_RMS_THRESHOLD,
           (unsigned int)g_on_candidate_windows,
           (unsigned int)ON_WINDOWS_REQUIRED,
           (unsigned int)g_off_candidate_windows,
           (unsigned int)OFF_WINDOWS_REQUIRED,
           (g_state == ST_ON) ? "ON" : "OFF");

    if (g_state == ST_OFF)
    {
        g_off_candidate_windows = 0;

        if (rms > ON_RMS_THRESHOLD)
        {
            if (g_on_candidate_windows < ON_WINDOWS_REQUIRED)
                g_on_candidate_windows++;

            if (g_on_candidate_windows >= ON_WINDOWS_REQUIRED)
            {
                g_state = ST_ON;
                g_on_candidate_windows = 0;
                printf("STATE -> ON | rms=%.5f\r\n", rms);
            }
        }
        else
        {
            g_on_candidate_windows = 0;
        }
    }
    else
    {
        g_on_candidate_windows = 0;

        if (rms < OFF_RMS_THRESHOLD)
        {
            if (g_off_candidate_windows < OFF_WINDOWS_REQUIRED)
                g_off_candidate_windows++;

            if (g_off_candidate_windows >= OFF_WINDOWS_REQUIRED)
            {
                g_state = ST_OFF;
                g_off_candidate_windows = 0;
                printf("STATE -> OFF | rms=%.5f\r\n", rms);
            }
        }
        else
        {
            g_off_candidate_windows = 0;
        }
    }

    return (g_state == ST_ON);
}

#if DEV_ADC_ONLY
static void DevAdcOnly_PrintWindow(const adc_window_stats_t *stats, uint16_t count)
{
    if ((stats == NULL) || (count == 0))
        return;

    uint16_t first5_count = (count < 5U) ? count : 5U;

    printf("ADC_WIN sampleRateHz=%u count=%u min=%.3f max=%.3f avg=%.3f rms=%.5f first5=[",
           (unsigned int)SAMPLE_RATE_HZ,
           (unsigned int)count,
           stats->min_v,
           stats->max_v,
           stats->avg_v,
           stats->rms_v);

    for (uint16_t i = 0; i < first5_count; i++)
    {
        printf((i == 0U) ? "%.3f" : ",%.3f", g_samples[i]);
    }

    printf("]\r\n");
}

static void DevAdcOnly_ReadWindow(void)
{
    float v = 0.0f;
    adc_window_stats_t stats;

    if (!ReadOneSample(&v))
        return;

    if (g_sample_index == 0U)
    {
        g_window_start_ts = HAL_GetTick();
    }

    g_samples[g_sample_index++] = v;

    if (g_sample_index < WINDOW_SIZE)
        return;

    CalculateWindowStats(g_samples, g_sample_index, &stats);

    if (UpdateLoadStateFromRms(stats.avg_v, stats.rms_v))
    {
        DevAdcOnly_PrintWindow(&stats, g_sample_index);
    }

    g_sample_index = 0;
}
#endif

// Функция чтения одного сэмпла
static int ReadOneSample(float *out_v)
{
    uint32_t adc = 0;
    float v = 0.0f;

    if (HAL_ADC_Start(&hadc1) != HAL_OK)
        return 0;

    if (HAL_ADC_PollForConversion(&hadc1, 10) != HAL_OK)
    {
        HAL_ADC_Stop(&hadc1);
        return 0;
    }

    adc = HAL_ADC_GetValue(&hadc1);
    HAL_ADC_Stop(&hadc1);

    v = AdcToVolts(adc);
    *out_v = v;
    return 1;
}

// Отправка окна как JSON
static void PublishWindow(float rms)
{
	   char payload[1200];
	    int len = 0;
	    uint16_t count = g_sample_index;

	    len += snprintf(payload + len, sizeof(payload) - len,
	                    "{\"tsStart\":%lu,\"sampleRateHz\":%u,\"count\":%u,\"rms\":%.5f,\"values\":[",
	                    (unsigned long)g_window_start_ts,
	                    (unsigned int)SAMPLE_RATE_HZ,
	                    (unsigned int)count,
	                    rms);

	    for (uint16_t i = 0; i < count; i++)
	    {
	        len += snprintf(payload + len, sizeof(payload) - len,
	                        (i == 0) ? "%.3f" : ",%.3f",
	                        g_samples[i]);
	    }

	    len += snprintf(payload + len, sizeof(payload) - len, "]}");

	    mqtt_publish(payload);
}

// Функции SCUM
static float ClampVoltage(float v)
{
    if (v < 0.02f)
        return 0.02f;

    if (v > 3.28f)
        return 3.28f;

    return v;
}

static float SyntheticSpike(uint32_t elapsed_ms, uint32_t center_ms, uint32_t width_ms, float amplitude)
{
    int32_t dt = (int32_t)elapsed_ms - (int32_t)center_ms;

    if (dt < 0)
        dt = -dt;

    if ((uint32_t)dt > width_ms)
        return 0.0f;

    float k = 1.0f - ((float)dt / (float)width_ms);

    return amplitude * k;
}

static float GenerateSyntheticSignalSample(uint32_t elapsed_ms)
{
    float t = elapsed_ms / 1000.0f;

    float amp = 0.0f;

    if (elapsed_ms < 3000U)
    {
        // 0-3 сек: почти простой
        amp = 0.04f;
    }
    else if (elapsed_ms < 12000U)
    {
        // 3-12 сек: плавный разгон
        float k = (elapsed_ms - 3000U) / 9000.0f;
        amp = 0.04f + 0.36f * k;
    }
    else if (elapsed_ms < 45000U)
    {
        // 12-45 сек: основная обработка
        amp = 0.40f;
    }
    else if (elapsed_ms < 55000U)
    {
        // 45-55 сек: спад нагрузки
        float k = (elapsed_ms - 45000U) / 10000.0f;
        amp = 0.40f - 0.28f * k;
    }
    else
    {
        // 55-60 сек: окончание операции
        amp = 0.06f;
    }

    // Основная синусоида
    float signal = amp * sinf(TWO_PI * 2.0f * t);

    // Дополнительная гармоника, чтобы сигнал был не идеально гладкий
    signal += 0.18f * amp * sinf(TWO_PI * 5.0f * t + 0.65f);

    // Повторяемые всплески нагрузки
    float spike_amp = 0.0f;

    spike_amp += SyntheticSpike(elapsed_ms, 16000U, 700U, 0.32f);
    spike_amp += SyntheticSpike(elapsed_ms, 28000U, 900U, 0.42f);
    spike_amp += SyntheticSpike(elapsed_ms, 39000U, 800U, 0.36f);

    if (spike_amp > 0.0f)
    {
        signal += spike_amp * sinf(TWO_PI * 8.0f * t);
        signal += 0.35f * spike_amp * sinf(TWO_PI * 13.0f * t + 0.4f);
    }

    // Маленькая повторяемая рябь, не random
    signal += 0.008f * sinf(TWO_PI * 17.0f * t + 1.2f);

    return ClampVoltage(VIRTUAL_GROUND_V + signal);
}

// функции запуска, остановки и кнопки
static void StartSyntheticSignal(void)
{
    g_synthetic_active = 1;
    g_synthetic_start_ms = HAL_GetTick();

    // Сбрасываем окно, чтобы не смешать АЦП и синтетический сигнал
    g_sample_index = 0;
    g_window_start_ts = 0;

    // Принудительно считаем, что оборудование в работе
    g_state = ST_ON;

    printf("SYNTHETIC SIGNAL START\r\n");
}

static void StopSyntheticSignal(void)
{
    g_synthetic_active = 0;

    // Сбрасываем неполное окно
    g_sample_index = 0;
    g_window_start_ts = 0;

    g_state = ST_OFF;

    printf("SYNTHETIC SIGNAL END\r\n");
}
//функция отправки синтетических окон
static void SyntheticSignal_Tick(void)
{
    if (!g_synthetic_active)
        return;

    uint32_t now = HAL_GetTick();
    uint32_t elapsed = now - g_synthetic_start_ms;

//    if (elapsed >= SYNTHETIC_SIGNAL_DURATION_MS)
//    {
//        StopSyntheticSignal();
//        return;
//    }

    if (g_sample_index == 0)
    {
        g_window_start_ts = now;
    }

    g_samples[g_sample_index++] = GenerateSyntheticSignalSample(elapsed);

    if (g_sample_index >= WINDOW_SIZE)
    {
        float rms = CalculateWindowRms(g_samples, g_sample_index);

        PublishWindow(rms);

        printf("SYNTHETIC WINDOW SENT | elapsed=%lu ms | rms=%.5f\r\n",
               (unsigned long)elapsed,
               rms);

        g_sample_index = 0;
    }
}

static void StartAdcListenMode(void)
{
    // Если работал синтетический сигнал — выключаем его
    g_synthetic_active = 0;

    // Сбрасываем окно, чтобы не смешать данные разных режимов
    g_sample_index = 0;
    g_window_start_ts = 0;

    g_adc_listen_active = 1;
    g_state = ST_OFF;
    g_on_candidate_windows = 0;
    g_off_candidate_windows = 0;

    printf("ADC LISTEN MODE START\r\n");
}

static void StopAdcListenMode(void)
{
    g_adc_listen_active = 0;

    // Сбрасываем неполное окно
    g_sample_index = 0;
    g_window_start_ts = 0;

    g_state = ST_OFF;
    g_on_candidate_windows = 0;
    g_off_candidate_windows = 0;

    printf("ADC LISTEN MODE STOP\r\n");
}

static void TestButton_Tick(void)
{
    GPIO_PinState current = HAL_GPIO_ReadPin(TEST_BUTTON_GPIO_Port, TEST_BUTTON_Pin);
    uint32_t now = HAL_GetTick();

    if (current != g_last_button_state &&
        (now - g_last_button_change_ms) > BUTTON_DEBOUNCE_MS)
    {
        g_last_button_change_ms = now;
        g_last_button_state = current;

        if (current == GPIO_PIN_RESET)
        {
            if (g_adc_listen_active)
            {
                StopAdcListenMode();
            }
            else
            {
                StartAdcListenMode();
            }
        }
    }
}

// Основная функция
void Potentiometer_Read(void)
{
	 float v = 0.0f;

	    if (!ReadOneSample(&v))
	        return;

	    if (g_sample_index == 0)
	    {
	        g_window_start_ts = HAL_GetTick();
	    }

	    g_samples[g_sample_index++] = v;

	    if (g_sample_index >= WINDOW_SIZE)
	    {
            adc_window_stats_t stats;
            CalculateWindowStats(g_samples, g_sample_index, &stats);

        // Publish only after several consecutive active windows confirm real load.
	        if (UpdateLoadStateFromRms(stats.avg_v, stats.rms_v))
	        {
	            PublishWindow(stats.rms_v);
	        }

	        g_sample_index = 0;
	    }
}
//void Potentiometer_Read(void)
//{
//    uint32_t adc = 0;
//    float v = 0.0f;
//    float I_equ = 0.0f;
//    if (HAL_ADC_Start(&hadc1) != HAL_OK)
//        return;
//
//    if (HAL_ADC_PollForConversion(&hadc1, 10) == HAL_OK)
//    {
//        adc = HAL_ADC_GetValue(&hadc1);
//        v = AdcToVolts(adc);
//
//    }
//    HAL_ADC_Stop(&hadc1);
//
//       uint32_t now = HAL_GetTick();
//
//       // Проверяем изменилось ли значение
//       if (fabsf(v - g_last_v) > EPS_V)
//       {
//           g_last_change_time = now;
//
//           if (g_state == ST_OFF)
//           {
//               g_state = ST_ON;
//               printf("STATE -> ON\r\n");
//           }
//       }
//
//       // Если давно нет изменений -> OFF
//       if (g_state == ST_ON && (now - g_last_change_time) > OFF_TIMEOUT_MS)
//       {
//           g_state = ST_OFF;
//           printf("STATE -> OFF\r\n");
//       }
//
//       g_last_v = v;
//
//       // Отправляем только если ON
//       if (g_state == ST_ON)
//       {
//           char payload[128];
//           snprintf(payload, sizeof(payload),
//                    "{\"ts\":%lu,\"v\":%.3f}",
//                    (unsigned long)now, v);
//
//           mqtt_publish(payload);
//       }
////    I_equ = v / 33.0f;     // "ток" через 33Ω, если бы это было на burden
////          uint32_t ts = HAL_GetTick();   // timestamp в миллисекундах
////          //-------Заглушки-------
////          float v_b = 0.0f;
////          float i_b = 0.0f;
////          float v_c = 0.0f;
////          float i_c = 0.0f;
////          //----------------------
////          printf("ADC: %lu | V: %.3f V | I: %.3f A\r\n", (unsigned long)adc, v, I_equ);
////          char payload[128];
////          int n = snprintf(payload, sizeof(payload),
////          		"{"
////                  	"\"ts\":%lu,"
////                      "\"phase_a\":{\"v\":%.3f,\"i\":%.6f},"
////                      "\"phase_b\":{\"v\":%.3f,\"i\":%.6f},"
////                      "\"phase_c\":{\"v\":%.3f,\"i\":%.6f}"
////                  "}",
////                  (unsigned long)ts,
////                  v, I_equ,
////                  v_b, i_b,
////       			v_c, i_c
////          );
////          if (n > 0 && n < (int)sizeof(payload))
////          {
////          	mqtt_publish(payload);   // <-- отправляем готовую строку
////          }
////          else
////          {
////          	printf("payload too long\r\n");
////          }
////
////    HAL_ADC_Stop(&hadc1);
//}

/* USER CODE END PFP */

/* Private user code ---------------------------------------------------------*/
/* USER CODE BEGIN 0 */


/* USER CODE END 0 */

/**
  * @brief  The application entry point.
  * @retval int
  */
int main(void)
{

  /* USER CODE BEGIN 1 */
#if !DEV_ADC_ONLY
	DeviceConfig config;
	char response[512];
#endif
  /* USER CODE END 1 */

  /* MCU Configuration--------------------------------------------------------*/

  /* Reset of all peripherals, Initializes the Flash interface and the Systick. */
  HAL_Init();

  /* USER CODE BEGIN Init */

  /* USER CODE END Init */

  /* Configure the system clock */
  SystemClock_Config();

  /* USER CODE BEGIN SysInit */

  /* USER CODE END SysInit */

  /* Initialize all configured peripherals */
  MX_GPIO_Init();
  MX_USART2_UART_Init();
  MX_ADC1_Init();
#if !DEV_ADC_ONLY
  MX_SPI1_Init();
#endif


  /* USER CODE BEGIN 2 */
#if !DEV_ADC_ONLY
  LOG_STEP("Firmware started");
  LOG_INFO("GPIO initialized");
  LOG_INFO("UART initialized");
  LOG_INFO("ADC initialized");
  LOG_INFO("SPI initialized");

//  printf("Starting W5500...\r\n");
  LOG_STEP("W5500 initialization started");
  // --- аппаратный сброс ---

  HAL_GPIO_WritePin(GPIOA, GPIO_PIN_11, GPIO_PIN_RESET);
  HAL_Delay(50);
  HAL_GPIO_WritePin(GPIOA, GPIO_PIN_11, GPIO_PIN_SET);
  HAL_Delay(200);
  LOG_INFO("W5500 reset completed");
//  printf("RESET OK\r\n");

  // назначаем функции
//  printf("registering SPI callbacks...\r\n");

  reg_wizchip_cs_cbfunc(cs_sel, cs_desel);
  reg_wizchip_spi_cbfunc(spi_rb, spi_wb);
  reg_wizchip_spiburst_cbfunc(spi_rb_burst, spi_wb_burst);
  LOG_INFO("W5500 SPI callbacks registered");
//  printf("callbacks OK\r\n");

//  int8_t wizchip_init(uint8_t* txsize, uint8_t* rxsize);

//  printf("SPI test...\r\n");
  LOG_STEP("SPI test started");
  cs_sel();
  uint8_t test = 0x00;
  HAL_SPI_Transmit(&hspi1, &test, 1, 100);
  cs_desel();
  LOG_INFO("SPI test completed");
//  printf("SPI test OK\r\n");

  uint8_t tx[4] = {0x00, 0x39, 0x00, 0x00}; // формат: [B0, B1, B2, dummy]
  uint8_t rx[4] = {0};
  cs_sel();
  HAL_SPI_TransmitReceive(&hspi1, tx, rx, 4, HAL_MAX_DELAY);
  cs_desel();
  LOG_INFO("W5500 version register: 0x%02X", rx[3]);

  LOG_STEP("wizchip_init started");
  uint8_t bufSize[8] = {2, 2, 2, 2, 2, 2, 2, 2};
  int result = wizchip_init(bufSize, bufSize);
//  printf("wizchip_init returned %d\r\n", result);
  if (result == 0)
  {
      LOG_INFO("wizchip_init completed successfully");
  }
  else
  {
      LOG_ERROR("wizchip_init failed, code=%d", result);
  }

  wiz_NetInfo netInfo = {
		  .mac = {0x00, 0x08, 0xdc, 0xab, 0xcd, 0xef}, // Mac-адрес
		  .ip = {192, 168, 0, 3}, // IP-адрес
		  .sn = {255, 255, 255, 0}};// Маска подсети
		  //.gw = {192, 168, 0, 1}}; // Адрес шлюза
  wizchip_setnetinfo(&netInfo);
  LOG_INFO("Network configuration applied");
  LOG_INFO("Device IP: %d.%d.%d.%d",
           netInfo.ip[0], netInfo.ip[1], netInfo.ip[2], netInfo.ip[3]);
//  printf("IP SET: %d.%d.%d.%d\r\n",
//		  netInfo.ip[0], netInfo.ip[1], netInfo.ip[2], netInfo.ip[3]);

  // --- читаем статус PHY ---
  uint8_t phystatus = getPHYCFGR();
//  printf("PHYCFG = 0x%02X\r\n", phystatus);
  LOG_INFO("PHY configuration register: 0x%02X", phystatus);

//  printf("Starting provisioning logic...\r\n")
  ;
  LOG_STEP("Provisioning logic started");
  Flash_Read_Config(&config);
  LOG_INFO("Configuration read from Flash");

  if(!Flash_Config_Valid(&config)){

//	  printf("Config NOT found in Flash. Requesting from server...\r\n");
	    LOG_WARN("Valid configuration not found in Flash");
	    LOG_STEP("Primary provisioning started");

	  uint32_t uid0 = HAL_GetUIDw0();
	  uint32_t uid1 = HAL_GetUIDw1();
	  uint32_t uid2 = HAL_GetUIDw2();

	  char device_id[25];
	  sprintf(device_id, "%08lX%08lX%08lX", uid0, uid1, uid2);
//	  printf("Device ID: %s\r\n", device_id);
	   LOG_INFO("Device UID: %s", device_id);

//	  printf("Waiting Ethernet link...\r\n");
	   LOG_STEP("Waiting for Ethernet link");
	  while(!Check_Link())
	  {
//		  printf("No link...\r\n");
		  LOG_WARN("Ethernet link is not available");
		  HAL_Delay(500);
	  }

//	  printf("Link is UP\r\n");

	  LOG_INFO("Ethernet link detected");
	  HAL_Delay(1000);

	  uint8_t server_ip[4] = {192,168,0,2};
	  int success = 0;

	  for(int attempt = 0; attempt < 5; attempt++)
	  {
//		  printf("HTTP attempt %d\r\n", attempt + 1);
		    LOG_STEP("HTTP provisioning attempt %d", attempt + 1);

		  memset(response, 0, sizeof(response));

//		  http_get_param(0, server_ip, 5200, device_id, response, sizeof(response));
//		  printf("HTTP response:\r\n%s\r\n", response);
//
//		  if(strstr(response, "200 OK"))
//		  {
//			  printf("HTTP SUCCES\r\n");
//			  success = 1;
//			  break;
//		  }
//		  printf("HTTP failed, retry in 1 sec...\r\n");

		  int http_result = http_get_param(0, server_ip, 5200, device_id, response, sizeof(response));

		     if (http_result == 0 && strstr(response, "200 OK"))
		     {
		         LOG_INFO("HTTP provisioning response status: 200 OK");
		         success = 1;
		         break;
		     }

		     LOG_WARN("HTTP provisioning attempt failed");
		     LOG_INFO("Retry in 1 second");

		  disconnect(0);
		  close(0);
		  HAL_Delay(1000);
	  }

	  if(!success)
	  {
//		  printf("Provisioning FAILED\r\n");
		  LOG_ERROR("Provisioning failed");
	  }
	  else
	  {
//		  printf("Provisioning OK\r\n");
		  LOG_INFO("Provisioning completed successfully");
	  }


	  char *json_body = strstr(response, "\r\n\r\n");
	    if(json_body)
	    {
	        json_body += 4;
	        LOG_INFO("HTTP body extracted");
	    }
	    else
	    {
	        json_body = response;
	        LOG_WARN("HTTP headers not found, using full response as JSON");
	    }

	   JSON_to_DeviceConfig(json_body, &config);

	   LOG_INFO("Provision JSON parsed");
	   if (Flash_Write_Config(&config) == HAL_OK)
	   {
	       LOG_INFO("Configuration saved to Flash");
	   }
	   else
	   {
	       LOG_ERROR("Flash write failed");
	   }

  }
  else
  {
	    LOG_INFO("Valid configuration found in Flash");
	    LOG_INFO("Provisioning skipped");
  }

//  printf("------ ACTIVE CONFIG ------\r\n");
//  printf("Host: %s\r\n", config.Host);
//  printf("Port: %d\r\n", config.Port);
//  printf("Username: %s\r\n", config.Username);
//  printf("Password: %s\r\n", config.Password);
//  printf("Secret: %s\r\n", config.Secret);
//  printf("Topic: %s\r\n", config.Topic);
  LOG_STEP("Active MQTT configuration");
  LOG_INFO("Host: %s", config.Host);
  LOG_INFO("Port: %d", config.Port);
  LOG_INFO("Username: %s", config.Username);
  LOG_INFO("Password: %s", config.Password);
  LOG_INFO("Secret: ******");
  LOG_INFO("Topic: %s", config.Topic);
  printf("----------------------------\r\n");


  MQTT_Config mqttConfig;

  strcpy(mqttConfig.Host, config.Host);
  mqttConfig.Port = config.Port;
  strcpy(mqttConfig.Username, config.Username);
  strcpy(mqttConfig.Password, config.Password);
  strcpy(mqttConfig.Topic, config.Topic);
  uint32_t uid0 = HAL_GetUIDw0();
  uint32_t uid1 = HAL_GetUIDw1();
  uint32_t uid2 = HAL_GetUIDw2();
  sprintf(mqttConfig.ClientId, "%08lX%08lX%08lX", uid0, uid1, uid2);

//  mqtt_init(&mqttConfig);
//  mqtt_tcp_connect();
//  mqtt_connect();
//  mqtt_publish("{\"hello\":\"from_stm\"}");

  LOG_STEP("MQTT client initialization started");
  mqtt_init(&mqttConfig);
  LOG_INFO("MQTT client initialized");

  while (1)
  {
      int tcp_rc;
      int mqtt_rc;

      LOG_STEP("MQTT TCP connection started");
      tcp_rc = mqtt_tcp_connect();
      LOG_INFO("MQTT TCP connect rc=%d", tcp_rc);

      if (tcp_rc != SOCK_OK)
      {
          LOG_WARN("MQTT TCP connect failed, retry in 1 second");
          HAL_Delay(1000);
          continue;
      }

      LOG_STEP("MQTT authorization started");
      mqtt_rc = mqtt_connect();
      LOG_INFO("MQTT connect rc=%d", mqtt_rc);

      if (mqtt_rc == 0)
      {
          LOG_INFO("MQTT broker connection established");
          break;
      }

      LOG_WARN("MQTT broker auth/connect failed, retry in 1 second");
      HAL_Delay(1000);
  }

  mqtt_publish("{\"hello\":\"from_stm\"}");
  LOG_INFO("Test MQTT message published");
#endif

//  uint32_t adc_value;
//  float voltage;
//  float power;
//  float I2;
//  float I_load;
////  float V_sin;
//  float sum_sq;
//  float offset;
//  float sum = 0.0f;
//  float Vrms;
//  float variance;
//  const int SAMPLES = 3000;
  /* USER CODE END 2 */

  /* Infinite loop */
  /* USER CODE BEGIN WHILE */
  while (1)
  {
      uint32_t now = HAL_GetTick();
#if DEV_ADC_ONLY
      static uint32_t last_sample_ms = 0;

      if ((now - last_sample_ms) >= SAMPLE_PERIOD_MS)
      {
          last_sample_ms = now;
          DevAdcOnly_ReadWindow();
      }
#else
	  mqtt_keepalive_tick();

	      TestButton_Tick();

	      if ((now - g_last_sample_ms) < SAMPLE_PERIOD_MS)
	      {
	          goto skip_sample_work;
	      }

	      g_last_sample_ms = now;

	      // if (g_synthetic_active)
	      // {
	      //     SyntheticSignal_Tick();
	      // }
	      // else
	      if (g_adc_listen_active)
	      {
	          /*
	           * Режим ручного прослушивания АЦП.
	           * Включается одиночным нажатием.
	           * Выключается повторным нажатием.
	           */
	          Potentiometer_Read();
	      }
	      else
	      {
	          /*
	           * Режим ожидания.
	           * Ничего не читаем и ничего не отправляем.
	           */
	      }

skip_sample_work:
#endif
    /* USER CODE END WHILE */

    /* USER CODE BEGIN 3 */
  }
  /* USER CODE END 3 */
}

/**
  * @brief System Clock Configuration
  * @retval None
  */
void SystemClock_Config(void)
{
  RCC_OscInitTypeDef RCC_OscInitStruct = {0};
  RCC_ClkInitTypeDef RCC_ClkInitStruct = {0};

  /** Configure the main internal regulator output voltage
  */
  __HAL_RCC_PWR_CLK_ENABLE();
  __HAL_PWR_VOLTAGESCALING_CONFIG(PWR_REGULATOR_VOLTAGE_SCALE1);

  /** Initializes the RCC Oscillators according to the specified parameters
  * in the RCC_OscInitTypeDef structure.
  */
  RCC_OscInitStruct.OscillatorType = RCC_OSCILLATORTYPE_HSI;
  RCC_OscInitStruct.HSIState = RCC_HSI_ON;
  RCC_OscInitStruct.HSICalibrationValue = RCC_HSICALIBRATION_DEFAULT;
  RCC_OscInitStruct.PLL.PLLState = RCC_PLL_NONE;
  if (HAL_RCC_OscConfig(&RCC_OscInitStruct) != HAL_OK)
  {
    Error_Handler();
  }

  /** Initializes the CPU, AHB and APB buses clocks
  */
  RCC_ClkInitStruct.ClockType = RCC_CLOCKTYPE_HCLK|RCC_CLOCKTYPE_SYSCLK
                              |RCC_CLOCKTYPE_PCLK1|RCC_CLOCKTYPE_PCLK2;
  RCC_ClkInitStruct.SYSCLKSource = RCC_SYSCLKSOURCE_HSI;
  RCC_ClkInitStruct.AHBCLKDivider = RCC_SYSCLK_DIV1;
  RCC_ClkInitStruct.APB1CLKDivider = RCC_HCLK_DIV1;
  RCC_ClkInitStruct.APB2CLKDivider = RCC_HCLK_DIV1;

  if (HAL_RCC_ClockConfig(&RCC_ClkInitStruct, FLASH_LATENCY_0) != HAL_OK)
  {
    Error_Handler();
  }
}

/**
  * @brief ADC1 Initialization Function
  * @param None
  * @retval None
  */
static void MX_ADC1_Init(void)
{

  /* USER CODE BEGIN ADC1_Init 0 */

  /* USER CODE END ADC1_Init 0 */

  ADC_ChannelConfTypeDef sConfig = {0};

  /* USER CODE BEGIN ADC1_Init 1 */

  /* USER CODE END ADC1_Init 1 */

  /** Configure the global features of the ADC (Clock, Resolution, Data Alignment and number of conversion)
  */
  hadc1.Instance = ADC1;
  hadc1.Init.ClockPrescaler = ADC_CLOCK_SYNC_PCLK_DIV2;
  hadc1.Init.Resolution = ADC_RESOLUTION_12B;
  hadc1.Init.ScanConvMode = DISABLE;
  hadc1.Init.ContinuousConvMode = ENABLE;
  hadc1.Init.DiscontinuousConvMode = DISABLE;
  hadc1.Init.ExternalTrigConvEdge = ADC_EXTERNALTRIGCONVEDGE_NONE;
  hadc1.Init.ExternalTrigConv = ADC_SOFTWARE_START;
  hadc1.Init.DataAlign = ADC_DATAALIGN_RIGHT;
  hadc1.Init.NbrOfConversion = 1;
  hadc1.Init.DMAContinuousRequests = DISABLE;
  hadc1.Init.EOCSelection = ADC_EOC_SINGLE_CONV;
  if (HAL_ADC_Init(&hadc1) != HAL_OK)
  {
    Error_Handler();
  }

  /** Configure for the selected ADC regular channel its corresponding rank in the sequencer and its sample time.
  */
  sConfig.Channel = ADC_CHANNEL_0;
  sConfig.Rank = 1;
  sConfig.SamplingTime = ADC_SAMPLETIME_480CYCLES;
  if (HAL_ADC_ConfigChannel(&hadc1, &sConfig) != HAL_OK)
  {
    Error_Handler();
  }
  /* USER CODE BEGIN ADC1_Init 2 */

  /* USER CODE END ADC1_Init 2 */

}

/**
  * @brief SPI1 Initialization Function
  * @param None
  * @retval None
  */
static void MX_SPI1_Init(void)
{

  /* USER CODE BEGIN SPI1_Init 0 */

  /* USER CODE END SPI1_Init 0 */

  /* USER CODE BEGIN SPI1_Init 1 */

  /* USER CODE END SPI1_Init 1 */
  /* SPI1 parameter configuration*/
  hspi1.Instance = SPI1;
  hspi1.Init.Mode = SPI_MODE_MASTER;
  hspi1.Init.Direction = SPI_DIRECTION_2LINES;
  hspi1.Init.DataSize = SPI_DATASIZE_8BIT;
  hspi1.Init.CLKPolarity = SPI_POLARITY_LOW;
  hspi1.Init.CLKPhase = SPI_PHASE_1EDGE;
  hspi1.Init.NSS = SPI_NSS_SOFT;
  hspi1.Init.BaudRatePrescaler = SPI_BAUDRATEPRESCALER_16;
  hspi1.Init.FirstBit = SPI_FIRSTBIT_MSB;
  hspi1.Init.TIMode = SPI_TIMODE_DISABLE;
  hspi1.Init.CRCCalculation = SPI_CRCCALCULATION_DISABLE;
  hspi1.Init.CRCPolynomial = 10;
  if (HAL_SPI_Init(&hspi1) != HAL_OK)
  {
    Error_Handler();
  }
  /* USER CODE BEGIN SPI1_Init 2 */

  /* USER CODE END SPI1_Init 2 */

}

/**
  * @brief USART2 Initialization Function
  * @param None
  * @retval None
  */
static void MX_USART2_UART_Init(void)
{

  /* USER CODE BEGIN USART2_Init 0 */

  /* USER CODE END USART2_Init 0 */

  /* USER CODE BEGIN USART2_Init 1 */

  /* USER CODE END USART2_Init 1 */
  huart2.Instance = USART2;
  huart2.Init.BaudRate = 115200;
  huart2.Init.WordLength = UART_WORDLENGTH_8B;
  huart2.Init.StopBits = UART_STOPBITS_1;
  huart2.Init.Parity = UART_PARITY_NONE;
  huart2.Init.Mode = UART_MODE_TX_RX;
  huart2.Init.HwFlowCtl = UART_HWCONTROL_NONE;
  huart2.Init.OverSampling = UART_OVERSAMPLING_16;
  if (HAL_UART_Init(&huart2) != HAL_OK)
  {
    Error_Handler();
  }
  /* USER CODE BEGIN USART2_Init 2 */

  /* USER CODE END USART2_Init 2 */

}

/**
  * @brief GPIO Initialization Function
  * @param None
  * @retval None
  */
static void MX_GPIO_Init(void)
{
  GPIO_InitTypeDef GPIO_InitStruct = {0};
  /* USER CODE BEGIN MX_GPIO_Init_1 */

  /* USER CODE END MX_GPIO_Init_1 */

  /* GPIO Ports Clock Enable */
  __HAL_RCC_GPIOC_CLK_ENABLE();
  __HAL_RCC_GPIOA_CLK_ENABLE();
  __HAL_RCC_GPIOB_CLK_ENABLE();

  /*Configure GPIO pin Output Level */
  HAL_GPIO_WritePin(GPIOA, W5500_RST_Pin|W5500_CS_Pin, GPIO_PIN_SET);

  /*Configure GPIO pin : TEST_BUTTON_Pin */
  GPIO_InitStruct.Pin = TEST_BUTTON_Pin;
  GPIO_InitStruct.Mode = GPIO_MODE_INPUT;
  GPIO_InitStruct.Pull = GPIO_NOPULL;
  HAL_GPIO_Init(TEST_BUTTON_GPIO_Port, &GPIO_InitStruct);

  /*Configure GPIO pins : W5500_RST_Pin W5500_CS_Pin */
  GPIO_InitStruct.Pin = W5500_RST_Pin|W5500_CS_Pin;
  GPIO_InitStruct.Mode = GPIO_MODE_OUTPUT_PP;
  GPIO_InitStruct.Pull = GPIO_NOPULL;
  GPIO_InitStruct.Speed = GPIO_SPEED_FREQ_LOW;
  HAL_GPIO_Init(GPIOA, &GPIO_InitStruct);

  /* USER CODE BEGIN MX_GPIO_Init_2 */

  /* USER CODE END MX_GPIO_Init_2 */
}

/* USER CODE BEGIN 4 */

/* USER CODE END 4 */

/**
  * @brief  This function is executed in case of error occurrence.
  * @retval None
  */
void Error_Handler(void)
{
  /* USER CODE BEGIN Error_Handler_Debug */
  /* User can add his own implementation to report the HAL error return state */
  __disable_irq();
  while (1)
  {
  }
  /* USER CODE END Error_Handler_Debug */
}
#ifdef USE_FULL_ASSERT
/**
  * @brief  Reports the name of the source file and the source line number
  *         where the assert_param error has occurred.
  * @param  file: pointer to the source file name
  * @param  line: assert_param error line source number
  * @retval None
  */
void assert_failed(uint8_t *file, uint32_t line)
{
  /* USER CODE BEGIN 6 */
  /* User can add his own implementation to report the file name and line number,
     ex: printf("Wrong parameters value: file %s on line %d\r\n", file, line) */
  /* USER CODE END 6 */
}
#endif /* USE_FULL_ASSERT */

