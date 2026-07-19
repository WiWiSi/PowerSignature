import { PlusOutlined } from "@ant-design/icons";
import { Button, Divider, Form, Input, type InputRef, Modal, Select, Space, TreeSelect } from "antd";
import type { FormInstance } from "antd";
import { useRef, useState } from "react";
import type { EquipmentFormValues, EquipmentTypeOption, WorkshopTreeNode } from "@/features/devices/ui/types";

type EquipmentModalProps = {
    open: boolean;
    form: FormInstance<EquipmentFormValues>;
    mode: "create" | "edit";
    machineTypeOptions: EquipmentTypeOption[];
    workshopTreeOptions: WorkshopTreeNode[];
    workshopLoading: boolean;
    createEquipmentLoading: boolean;
    onSubmit: () => void;
    onCancel: () => void;
    onCreateMachineType: (name: string) => Promise<void>;
    createMachineTypeLoading: boolean;
};

export function EquipmentModal({
    open,
    form,
    mode,
    machineTypeOptions,
    workshopTreeOptions,
    workshopLoading,
    createEquipmentLoading,
    onSubmit,
    onCancel,
    onCreateMachineType,
    createMachineTypeLoading,
}: EquipmentModalProps) {
    const [name, setName] = useState("");
    const inputRef = useRef<InputRef>(null);
    const isEditMode = mode === "edit";

    const addItem = async (e: React.MouseEvent<HTMLButtonElement | HTMLAnchorElement>) => {
        e.preventDefault();
        const trimmed = name.trim();
        if (!trimmed) return;
        await onCreateMachineType(trimmed);
        setName("");
    };

    const onNameChange = (event: React.ChangeEvent<HTMLInputElement>) => {
        setName(event.target.value);
    };

    return (
        <Modal
            title={isEditMode ? "Редактирование оборудования" : "Новое оборудование"}
            open={open}
            onOk={onSubmit}
            onCancel={onCancel}
            confirmLoading={createEquipmentLoading}
            okText={isEditMode ? "Сохранить" : "Добавить"}
            cancelText="Отмена"
        >
            <Form layout="vertical" form={form}>
                <Form.Item
                    label="Цех / участок"
                    name="workshopSection"
                    rules={[{ required: true, message: "Укажите цех и участок" }]}
                >
                    <TreeSelect
                        showSearch
                        allowClear
                        treeData={workshopTreeOptions}
                        loading={workshopLoading}
                        treeDefaultExpandAll
                        placeholder="Выберите участок"
                        notFoundContent={workshopLoading ? "Загрузка..." : "Нет доступных участков"}
                    />
                </Form.Item>

                <Form.Item
                    label="Название оборудования"
                    name="name"
                    rules={[{ required: true, message: "Укажите название" }]}
                >
                    <Input placeholder="Например, Токарный станок №7" />
                </Form.Item>

                <Form.Item
                    label="Инвентарный номер"
                    name="inventoryNumber"
                    rules={[{ required: true, message: "Укажите инвентарный номер" }]}
                >
                    <Input placeholder="Например, INV-2026-0017" />
                </Form.Item>

                <Form.Item
                    label="Тип оборудования"
                    name="typeId"
                    rules={[{ required: true, message: "Выберите тип" }]}
                >
                    <Select
                        options={machineTypeOptions}
                        placeholder="Выберите тип оборудования"
                        popupRender={(menu) => (
                            <>
                                {menu}
                                <Divider style={{ margin: "8px 0" }} />
                                <Space style={{ padding: "0 8px 4px" }}>
                                    <Input
                                        placeholder="Тип оборудования"
                                        ref={inputRef}
                                        value={name}
                                        onChange={onNameChange}
                                        onKeyDown={(e) => e.stopPropagation()}
                                    />
                                    <Button
                                        type="text"
                                        icon={<PlusOutlined />}
                                        onClick={addItem}
                                        loading={createMachineTypeLoading}
                                    >
                                        Добавить
                                    </Button>
                                </Space>
                            </>
                        )}
                    />
                </Form.Item>
            </Form>
        </Modal>
    );
}
