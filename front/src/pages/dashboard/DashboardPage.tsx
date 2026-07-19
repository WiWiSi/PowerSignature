//Это заглушка под главную страницу после логина
//Позже туда можно положить:
// layout
// карточки
// таблицы
// статистику
import {DashboardForm} from "@/features/dashboard/ui/DashboardForm.tsx";

export function DashboardPage() {
    return (
        <div>
            <DashboardForm/>
        </div>
    );
}