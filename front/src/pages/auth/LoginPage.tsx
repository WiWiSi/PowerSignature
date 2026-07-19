import { LoginForm } from "@/features/auth/ui/LoginForm";
import { Layout, Typography } from "antd";
import { motion } from "framer-motion";

const { Title, Text } = Typography;

export function LoginPage() {
    return (
        <Layout
            style={{
                minHeight: "100vh",
                display: "flex",
                alignItems: "center",
                justifyContent: "center",
                background: "url('/background.png') center / cover no-repeat",
            }}
        >
            <div
                style={{
                    display: "flex",
                    gap: 76,
                    alignItems: "stretch",
                    justifyContent: "center",
                    flexWrap: "wrap",
                    padding: 32,
                }}
            >
                <div
                    style={{
                        flex: "0 1 min(460px, calc(100vw - 32px))",
                        width: "min(460px, calc(100vw - 32px))",
                        maxWidth: 460,
                        marginTop: -38,
                        display: "flex",
                        flexDirection: "column",
                        justifyContent: "center",
                    }}
                >
                    <div
                        style={{
                            width: 82,
                            height: 82,
                            borderRadius: 18,
                            background: "#ffffff",
                            display: "flex",
                            alignItems: "center",
                            justifyContent: "center",
                            marginBottom: 20,
                            boxShadow: "0 14px 30px rgba(15, 23, 42, 0.08)",
                        }}
                    >
                        <img src="/technology.png" width={48} alt="Power Signature" />
                    </div>

                    <Text
                        style={{
                            color: "#2563eb",
                            fontWeight: 600,
                            display: "block",
                            marginBottom: 8,
                            fontSize: "clamp(14px, 1vw, 18px)",
                            lineHeight: 1.15,
                        }}
                    >
                        Добро пожаловать
                    </Text>

                    <Title
                        level={2}
                        style={{
                            marginTop: 0,
                            marginBottom: 12,
                            fontSize: "clamp(30px, 2.4vw, 42px)",
                            lineHeight: 1.08,
                            color: "#0f172a",
                        }}
                    >
                        Power Signature
                    </Title>

                    <Text
                        type="secondary"
                        style={{
                            fontSize: "clamp(13px, 0.95vw, 16px)",
                            lineHeight: 1.35,
                            color: "#60708d",
                        }}
                    >
                        Система мониторинга и анализа состояния оборудования на основе сигнатуры тока
                    </Text>
                </div>

                <motion.div
                    initial={{ opacity: 0, y: 30 }}
                    animate={{ opacity: 1, y: 0 }}
                    transition={{ duration: 0.4 }}
                    style={{
                        flex: "0 1 min(460px, calc(100vw - 32px))",
                        width: "min(460px, calc(100vw - 32px))",
                    }}
                >
                    <LoginForm />
                </motion.div>
            </div>
        </Layout>
    );
}
