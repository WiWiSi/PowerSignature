import type { ReactNode } from "react";
import { Card, Typography } from "antd";
import { motion } from "framer-motion";
const { Text, Title } = Typography;

type CardProps = {
    icon: ReactNode;
    title: string;
    value: string | number;
    accentBg: string;
    accentColor?: string;
    extraText?: string;
    highlighted?: boolean;
};
const MotionCard = motion(Card);
const CardInfo = ({
                      icon,
                      title,
                      value,
                      accentBg,
                      accentColor = "#fff",
                      extraText,
                      highlighted = false,
                  }: CardProps) => {
    return (
        <MotionCard

           variant="borderless"

            // Анимация при наведении (hover)
           whileHover={{
               scale: 1.03,
               y: -5,
               boxShadow: "0 12px 32px rgba(15, 23, 42, 0.12)"
           }}
            // Анимация при клике (tap)
           whileTap={{ scale: 0.98 }}
            // Плавность перехода (transition)
           transition={{ type: "spring", stiffness: 300, damping: 20 }}

            style={{

                height: "100%",
                borderRadius: 18,
                minHeight: 150,
                boxShadow: "0 8px 24px rgba(15, 23, 42, 0.06)",
                background: highlighted
                    ? "linear-gradient(135deg, #2563eb 0%, #06b6d4 100%)"
                    : "#ffffff",
                cursor: "pointer"
            }}
            styles={{
                body: {
                    padding: 20,
                    height: "100%",
                },
            }}
        >
            <div
                style={{
                    height: "100%",
                    display: "flex",
                    flexDirection: "column",
                    justifyContent: "space-between",
                }}
            >
                <div
                    style={{
                        display: "flex",
                        alignItems: "flex-start",
                        justifyContent: "space-between",
                        gap: 12,
                    }}
                >
                    <Text
                        style={{
                            fontSize: 15,
                            fontWeight: 500,
                            color: highlighted ? "rgba(255,255,255,0.9)" : "#111827",
                        }}
                    >
                        {title}
                    </Text>

                    <div
                        style={{
                            width: 42,
                            height: 42,
                            borderRadius: 14,
                            background: accentBg,
                            color: accentColor,
                            display: "flex",
                            alignItems: "center",
                            justifyContent: "center",
                            fontSize: 18,
                            flexShrink: 0,
                            boxShadow: "0 6px 14px rgba(15, 23, 42, 0.08)",
                        }}
                    >
                        {icon}
                    </div>
                </div>

                <div>
                    <Title
                        level={2}
                        style={{
                            margin: "14px 0 6px 0",
                            fontSize: 34,
                            lineHeight: 1,
                            color: highlighted ? "#fff" : "#111827",
                        }}
                    >
                        {value}
                    </Title>

                    <Text
                        style={{
                            fontSize: 13,
                            color: highlighted ? "rgba(255,255,255,0.78)" : "#6b7280",
                        }}
                    >
                        {extraText}
                    </Text>
                </div>
            </div>
        </MotionCard>
    );
};

export default CardInfo;