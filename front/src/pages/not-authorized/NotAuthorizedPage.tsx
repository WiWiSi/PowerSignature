import {useNavigate} from "react-router-dom";
import {Button, Result} from "antd";
const NotAuthorizedPage = () => {
    const navigate = useNavigate();
    return (
        <Result
            status="403"
            title="403"
            subTitle="Sorry, you are not authorized to access this page."
            extra={<Button type="primary" onClick={() => navigate("/", { replace: true })}>Back Home</Button>}
        />
    );
};

export default NotAuthorizedPage;