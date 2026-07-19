import { DownOutlined } from "@ant-design/icons";
import { Popover } from "antd";
import "./PatternVersionsCell.css";

type PatternVersionsCellProps = {
    files: string[];
    detailName: string;
};

const getVersionsLabel = (count: number) => {
    const mod10 = count % 10;
    const mod100 = count % 100;

    if (mod10 === 1 && mod100 !== 11) return `${count} версия`;
    if (mod10 >= 2 && mod10 <= 4 && (mod100 < 12 || mod100 > 14)) return `${count} версии`;
    return `${count} версий`;
};

function PatternVersionsCell({ files, detailName }: PatternVersionsCellProps) {
    const items = files.filter((file) => file.trim().length > 0);
    const count = items.length;

    if (count === 0) {
        return "—";
    }

    if (count === 1) {
        return items[0];
    }

    const content = (
        <div className="pattern-versions-cell__content">
            <div className="pattern-versions-cell__title">{detailName}</div>
            <div className="pattern-versions-cell__list">
                {items.map((item) => (
                    <div key={item} className="pattern-versions-cell__item" title={item}>
                        {item}
                    </div>
                ))}
            </div>
        </div>
    );

    return (
        <Popover trigger="click" content={content} placement="bottomLeft">
            <button type="button" className="pattern-versions-cell__button">
                <span className="pattern-versions-cell__label">{getVersionsLabel(count)}</span>
                <DownOutlined className="pattern-versions-cell__icon" />
            </button>
        </Popover>
    );
}

export default PatternVersionsCell;
