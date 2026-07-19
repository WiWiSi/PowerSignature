import React from "react";
import {Dropdown} from "antd";
import type {MenuProps} from "antd";

type RowContextMenuProps<T> = {
    record: T;
    items: MenuProps["items"];
    onClick?: (key: string, record: T) => void;
    children: React.ReactElement;
};

export function RowContextMenu<T>({
                                      record,
                                      items,
                                      onClick,
                                      children,
                                  }: RowContextMenuProps<T>) {
    return (
        <Dropdown
            trigger={["contextMenu"]}
            menu={{
                items,
                onClick: ({key}) => onClick?.(String(key), record),
            }}
        >
            {children}
        </Dropdown>
    );
}