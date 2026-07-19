import { Form, Input, Modal } from "antd";
import type { FormInstance } from "antd";
import type { ControllerFormValues } from "@/features/devices/ui/types";

type ControllerModalProps = {
    open: boolean;
    form: FormInstance<ControllerFormValues>;
    onSubmit: () => void;
    onCancel: () => void;
};

export function ControllerModal({ open, form, onSubmit, onCancel }: ControllerModalProps) {
    return (
        <Modal
            title="Новый микроконтроллер"
            open={open}
            onOk={onSubmit}
            onCancel={onCancel}
            okText="Добавить"
            cancelText="Отмена"
        >
            <Form layout="vertical" form={form}>
                <Form.Item
                    label="Имя контроллера"
                    name="name"
                    rules={[{ required: true, message: "Укажите имя" }]}
                >
                    <Input placeholder="Например, ESP32-Цех-07" />
                </Form.Item>
                <Form.Item
                    label="IP-адрес"
                    name="ip"
                    rules={[
                        { required: true, message: "Укажите IP-адрес" },
                        {
                            pattern:
                                /^(25[0-5]|2[0-4]\d|1\d\d|[1-9]?\d)(\.(25[0-5]|2[0-4]\d|1\d\d|[1-9]?\d)){3}$/,
                            message: "Введите корректный IPv4-адрес",
                        },
                    ]}
                >
                    <Input placeholder="192.168.10.70" />
                </Form.Item>
                <Form.Item
                    label="Версия прошивки"
                    name="firmware"
                    rules={[{ required: true, message: "Укажите версию" }]}
                >
                    <Input placeholder="v1.5.0" />
                </Form.Item>
            </Form>
        </Modal>
    );
}
