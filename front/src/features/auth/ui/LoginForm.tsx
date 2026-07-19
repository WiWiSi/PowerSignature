import { Button, Card, Checkbox, Flex, Form, Input, Typography, message } from "antd";
import { useAppDispatch } from "@/app/store/hooks";
import { login } from "@/features/auth/api";
import { setSession } from "@/features/auth/model";
import { useNavigate } from "react-router-dom";
import { LockOutlined, UserOutlined } from "@ant-design/icons";
import { useState } from "react";
import axios from "axios";

const { Title, Text } = Typography;

type LoginFormValues = {
    login: string;
    password: string;
    remember: boolean;
};

type AuthErrorResponse = {
    success?: boolean;
    message?: string;
};

export function LoginForm() {
    const dispatch = useAppDispatch();
    const navigate = useNavigate();
    const [loading, setLoading] = useState(false);

    return (
        <Card
            style={{
                width: "100%",
                borderRadius: 20,
                background: "rgba(255, 255, 255, 0.92)",
                backdropFilter: "blur(6px)",
                border: "1px solid rgba(255, 255, 255, 0.7)",
                boxShadow: "0 20px 48px rgba(15, 23, 42, 0.18)",
            }}
            styles={{
                body: {
                    padding: 36,
                },
            }}
        >
            <div style={{ textAlign: "center", marginBottom: 28 }}>
                <Title level={3} style={{ margin: 0 }}>
                    Вход в систему
                </Title>
                <Text type="secondary">Power Signature</Text>
            </div>

            <Form
                disabled={loading}
                layout="vertical"
                initialValues={{ remember: true }}
                onFinish={async (values: LoginFormValues) => {
                    if (loading) return;

                    const loginValue = values.login.trim();

                    try {
                        setLoading(true);
                        const data = await login({
                            login: loginValue,
                            password: values.password,
                        });

                        dispatch(
                            setSession({
                                userId: data.userId,
                                lastName: data.lastName,
                                firstName: data.firstName,
                                surname: data.surname ?? "",
                                roleName: data.roleName,
                                roleCode: data.roleCode,
                                accessToken: data.accessToken,
                                remember: values.remember,
                            })
                        );

                        navigate("/", { replace: true });
                    } catch (error) {
                        if (axios.isAxiosError<AuthErrorResponse>(error) && error.response?.status === 401) {
                            message.error("Неверный логин или пароль");
                        } else if (axios.isAxiosError<AuthErrorResponse>(error) && error.response?.status === 403) {
                            message.error(error.response.data?.message || "Учетная запись заблокирована.");
                        } else {
                            message.error("Не удалось войти. Проверьте подключение и попробуйте снова");
                        }
                    } finally {
                        setLoading(false);
                    }
                }}
            >
                <Form.Item
                    label="Логин"
                    name="login"
                    rules={[{ required: true, message: "Введите логин" }]}
                    required={false}
                >
                    <Input
                        size="large"
                        prefix={<UserOutlined />}
                        autoComplete="username"
                        placeholder="Введите логин"
                    />
                </Form.Item>

                <Form.Item
                    label="Пароль"
                    name="password"
                    rules={[{ required: true, message: "Введите пароль" }]}
                    required={false}
                >
                    <Input.Password
                        size="large"
                        prefix={<LockOutlined />}
                        autoComplete="current-password"
                        placeholder="Введите пароль"
                    />
                </Form.Item>

                <Form.Item>
                    <Flex justify="space-between" align="center">
                        <Form.Item name="remember" valuePropName="checked" noStyle>
                            <Checkbox>Запомнить меня</Checkbox>
                        </Form.Item>
                        <Button type="link" style={{ padding: 0 }}>
                            Забыли пароль?
                        </Button>
                    </Flex>
                </Form.Item>

                <Button type="primary" htmlType="submit" block size="large" loading={loading}>
                    Войти
                </Button>
            </Form>
        </Card>
    );
}
