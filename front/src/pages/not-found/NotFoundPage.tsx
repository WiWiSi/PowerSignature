import {Button, Result} from "antd";
import { useNavigate } from "react-router-dom";

//Это страница для несуществующих маршрутов.

export function NotFoundPage() {
    const navigate = useNavigate();
    return (
        <Result
            status="404"
            title="404"
            subTitle="Sorry, the page you visited does not exist."
            extra={<Button type="primary" onClick={() => navigate("/", { replace: true })}>Back Home</Button>}
        />
    );
}