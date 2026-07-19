import { Form, Modal, Select } from "antd";
import type { FormInstance } from "antd";
import type { BindingFormValues } from "@/features/devices/ui/types";

type BindingOption = {
    value: string;
    label: string;
};

type BindingModalProps = {
    open: boolean;
    form: FormInstance<BindingFormValues>;
    equipmentOptions: BindingOption[];
    controllerOptions: BindingOption[];
    showEquipmentSelect: boolean;
    onSubmit: () => void;
    onCancel: () => void;
};

export function BindingModal({
    open,
    form,
    equipmentOptions,
    controllerOptions,
    showEquipmentSelect,
    onSubmit,
    onCancel,
}: BindingModalProps) {
    return (
        <Modal
            title="Привязка контроллера"
            open={open}
            onOk={onSubmit}
            onCancel={onCancel}
            okText="Сохранить"
            cancelText="Отмена"
        >
            <Form layout="vertical" form={form}>
                {showEquipmentSelect ? (
                    <Form.Item
                        label="Оборудование"
                        name="equipmentId"
                        rules={[{ required: true, message: "Выберите оборудование" }]}
                    >
                        <Select
                            showSearch
                            options={equipmentOptions}
                            placeholder="Выберите оборудование"
                        />
                    </Form.Item>
                ) : null}
                <Form.Item
                    label="Контроллер"
                    name="controllerId"
                    rules={[{ required: true, message: "Выберите контроллер" }]}
                >
                    <Select
                        showSearch
                        options={controllerOptions}
                        placeholder="Выберите контроллер"
                    />
                </Form.Item>
            </Form>
        </Modal>
    );
}
