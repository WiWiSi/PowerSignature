import { TreeSelect } from "antd";
import "./WorkshopSectionsTreeSelect.css";

export type WorkshopTreeOption = {
    title: string;
    value: string;
    key: string;
    selectable?: boolean;
    disabled?: boolean;
    children?: WorkshopTreeOption[];
};

type WorkshopSectionsTreeSelectProps = {
    value?: string[];
    onChange?: (value: string[]) => void;
    treeData: WorkshopTreeOption[];
    placeholder?: string;
};

function WorkshopSectionsTreeSelect({
    value,
    onChange,
    treeData,
    placeholder = "Выберите участки",
}: WorkshopSectionsTreeSelectProps) {
    return (
        <TreeSelect
            value={value}
            onChange={(nextValue) => onChange?.((nextValue ?? []) as string[])}
            treeData={treeData}
            treeCheckable
            showSearch
            allowClear
            placeholder={placeholder}
            className="workshop-sections-tree-select"
            popupClassName="workshop-sections-tree-select__popup"
            treeDefaultExpandAll={false}
            showCheckedStrategy={TreeSelect.SHOW_CHILD}
            treeNodeFilterProp="title"
            maxTagCount="responsive"
            notFoundContent="Нет участков"
        />
    );
}

export default WorkshopSectionsTreeSelect;
