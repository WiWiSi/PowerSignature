import { Form, Input, Modal } from "antd";
import type { FormInstance } from "antd";

export type CreatePatternFormValues = {
    partName: string;
    partCode: string;
    partDescription?: string;
};

type CreatePatternModalProps = {
    open: boolean;
    form: FormInstance<CreatePatternFormValues>;
    loading: boolean;
    onSubmit: () => void;
    onCancel: () => void;
};

const DESCRIPTION_MAX_LENGTH = 1000;

function CreatePatternModal({
    open,
    form,
    loading,
    onSubmit,
    onCancel,
}: CreatePatternModalProps) {
    return (
        <Modal
            title="Использовать как эталон"
            open={open}
            onOk={onSubmit}
            onCancel={onCancel}
            okText="Создать эталон"
            cancelText="Отмена"
            confirmLoading={loading}
            destroyOnHidden
        >
            <Form form={form} layout="vertical">
                <Form.Item
                    label="Название детали"
                    name="partName"
                    rules={[
                        { required: true, message: "Введите название детали" },
                        { whitespace: true, message: "Введите название детали" },
                    ]}
                >
                    <Input placeholder="Например, Корпус редуктора" maxLength={255} />
                </Form.Item>

                <Form.Item
                    label="Код детали"
                    name="partCode"
                    rules={[
                        { required: true, message: "Введите код детали" },
                        { whitespace: true, message: "Введите код детали" },
                    ]}
                >
                    <Input placeholder="Например, DET-001" maxLength={255} />
                </Form.Item>

                <Form.Item label="Описание" name="partDescription">
                    <Input.TextArea
                        placeholder="Краткое описание детали"
                        autoSize={{ minRows: 3, maxRows: 6 }}
                        maxLength={DESCRIPTION_MAX_LENGTH}
                    />
                </Form.Item>
            </Form>
        </Modal>
    );
}

export default CreatePatternModal;
