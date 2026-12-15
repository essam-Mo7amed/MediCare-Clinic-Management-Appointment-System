import { useLanguage } from '@/app/language.js';
import FullCalendar from '@fullcalendar/react';
import timeGridPlugin from '@fullcalendar/timegrid';
import luxonPlugin from '@fullcalendar/luxon3';
import { calendarEvents } from '@/logic/appointment-management.js';

export default function DoctorCalendar({ date, period, zone, items }) {
  const { ar } = useLanguage();
  return (
    <FullCalendar
      direction={ar ? 'rtl' : 'ltr'}
      locale={ar ? 'ar-eg' : 'en'}
      scrollTime="08:00:00"
      plugins={[timeGridPlugin, luxonPlugin]}
      initialView={period === 'day' ? 'timeGridDay' : 'timeGridWeek'}
      firstDay={1}
      initialDate={date}
      timeZone={zone}
      headerToolbar={false}
      height={620}
      allDaySlot={false}
      editable={false}
      events={calendarEvents(items)}
    />
  );
}
