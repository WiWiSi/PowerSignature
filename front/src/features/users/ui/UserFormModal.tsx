import { useEffect } from "react";
import { Col, Form, Input, Modal, Row, Select } from "antd";
import type { FormInstance } from "antd";
import WorkshopSectionsTreeSelect, { type WorkshopTreeOption } from "@/features/users/ui/WorkshopSectionsTreeSelect.tsx";

type UserFormMode = "create" | "edit";

type UserFormValues = {
    lastName: string;
    firstName: string;
    surname?: string;
    login?: string;
    password?: string;
    roleId: string;
    workshopSectionIds: string[];
};

type RoleOption = {
    label: string;
    value: string;
};

type UserFormModalProps = {
    open: boolean;
    mode: UserFormMode;
    form: FormInstance<UserFormValues>;
    saving?: boolean;
    initialValues?: Partial<UserFormValues>;
    roleOptions: RoleOption[];
    workshopTreeData: WorkshopTreeOption[];
    onCancel: () => void;
    onSubmit: () => void;
};

function UserFormModal({
    open,
    mode,
    form,
    saving = false,
    initialValues,
    roleOptions,
    workshopTreeData,
    onCancel,
    onSubmit,
}: UserFormModalProps) {
    useEffect(() => {
        if (!open) return;

        form.resetFields();
        form.setFieldsValue({
            lastName: initialValues?.lastName ?? "",
            firstName: initialValues?.firstName ?? "",
            surname: initialValues?.surname ?? "",
            login: initialValues?.login ?? "",
            password: "",
            roleId: initialValues?.roleId ?? undefined,
            workshopSectionIds: initialValues?.workshopSectionIds ?? [],
        });
    }, [open, mode, initialValues, form]);

    const isEdit = mode === "edit";
    const isCreate = mode === "create";

    return (
        <Modal
            title={isEdit ? "Редактирование пользователя" : "Добавление пользователя"}
            open={open}
            onCancel={onCancel}
            onOk={() => void onSubmit()}
            okText={isEdit ? "Сохранить" : "Добавить"}
            cancelText="Отмена"
            confirmLoading={saving}
            destroyOnHidden
            width={760}
        >
            <Form form={form} layout="vertical">
                <Row gutter={24}>
                    <Col xs={24} md={12}>
                        <Form.Item
                            name="lastName"
                            label="Фамилия"
                            rules={[{ required: true, message: "Введите фамилию" }]}
                        >
                            <Input placeholder="Введите фамилию" />
                        </Form.Item>

                        <Form.Item
                            name="firstName"
                            label="Имя"
                            rules={[{ required: true, message: "Введите имя" }]}
                        >
                            <Input placeholder="Введите имя" />
                        </Form.Item>

                        <Form.Item name="surname" label="Отчество">
                            <Input placeholder="Введите отчество" />
                        </Form.Item>
                        {isCreate ? (
                            <Form.Item
                                name="login"
                                label="Логин"
                                rules={[{ required: true, message: "Введите логин" }]}
                            >
                                <Input placeholder="Введите логин" autoComplete="username" />
                            </Form.Item>
                        ) : null}
                    </Col>

                    <Col xs={24} md={12}>
                        {isCreate ? (
                            <Form.Item
                                name="password"
                                label="Пароль"
                                rules={[{ required: true, message: "Введите пароль" }]}
                            >
                                <Input.Password placeholder="Введите пароль" autoComplete="new-password" />
                            </Form.Item>
                        ) : null}

                        <Form.Item
                            name="roleId"
                            label="Роль"
                            rules={[{ required: true, message: "Выберите роль" }]}
                        >
                            <Select placeholder="Выберите роль" options={roleOptions} />
                        </Form.Item>

                        <Form.Item name="workshopSectionIds" label="Участки">
                            <WorkshopSectionsTreeSelect treeData={workshopTreeData} />
                        </Form.Item>
                    </Col>
                </Row>
            </Form>
        </Modal>
    );
}

export default UserFormModal;
