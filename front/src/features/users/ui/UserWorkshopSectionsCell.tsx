import { DownOutlined } from "@ant-design/icons";
import { Popover } from "antd";
import "./UserWorkshopSectionsCell.css";

type UserWorkshopSectionsCellProps = {
    sections?: string[] | null;
};

const getSectionsLabel = (count: number) => {
    const mod10 = count % 10;
    const mod100 = count % 100;

    if (mod10 === 1 && mod100 !== 11) return `${count} участок`;
    if (mod10 >= 2 && mod10 <= 4 && (mod100 < 12 || mod100 > 14)) return `${count} участка`;
    return `${count} участков`;
};

function UserWorkshopSectionsCell({ sections }: UserWorkshopSectionsCellProps) {
    const items = sections ?? [];
    const count = items.length;

    if (count === 0) {
        return "—";
    }

    const compactLabel = count === 1 ? items[0] : getSectionsLabel(count);

    const content = (
        <div className="user-workshop-sections-cell__content">
            <div className="user-workshop-sections-cell__title">Участки</div>
            <div className="user-workshop-sections-cell__list">
                {items.map((item) => (
                    <div key={item} className="user-workshop-sections-cell__item">
                        {item}
                    </div>
                ))}
            </div>
        </div>
    );

    return (
        <Popover trigger="click" content={content} placement="bottomLeft">
            <button type="button" className="user-workshop-sections-cell__button">
                <span className="user-workshop-sections-cell__label">{compactLabel}</span>
                <DownOutlined className="user-workshop-sections-cell__icon" />
            </button>
        </Popover>
    );
}

export default UserWorkshopSectionsCell;
