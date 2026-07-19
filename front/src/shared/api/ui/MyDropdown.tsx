import React from "react";
import { Dropdown } from "antd";
import type { MenuProps } from "antd";
import type { DropdownProps } from "antd/es/dropdown/dropdown";

type RowContextMenuProps<T> = {
    record: T;
    items: MenuProps["items"];
    onClick?: (key: string, record: T) => void;
    children: React.ReactElement;
    trigger?: DropdownProps["trigger"];
};

export function RowContextMenu<T>({
    record,
    items,
    onClick,
    children,
    trigger = ["contextMenu"],
}: RowContextMenuProps<T>) {
    return (
        <Dropdown
            trigger={trigger}
            menu={{
                items,
                onClick: ({ key }) => onClick?.(String(key), record),
            }}
        >
            {children}
        </Dropdown>
    );
}
