/*
 * json_parse.h
 *
 *  Created on: Feb 19, 2026
 *      Author: User
 */

#ifndef INC_JSON_PARSER_H_
#define INC_JSON_PARSER_H_

#include "flash.h"
#include "cJSON.h"

void JSON_to_DeviceConfig(const char *json, DeviceConfig *cfg);

#endif /* INC_JSON_PARSER_H_ */
