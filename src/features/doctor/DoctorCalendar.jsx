import FullCalendar from '@fullcalendar/react';
import timeGridPlugin from '@fullcalendar/timegrid';
import luxonPlugin from '@fullcalendar/luxon3';
import { calendarEvents } from '@/logic/appointment-management.js';

export default function DoctorCalendar({ date, period, zone, items }) {
  return (
    <FullCalendar
      plugins={[timeGridPlugin, luxonPlugin]}
      initialView={period === 'day' ? 'timeGridDay' : 'timeGridWeek'}
      firstDay={1}
      initialDate={date}
      timeZone={zone}
      headerToolbar={false}
      height="auto"
      allDaySlot={false}
      editable={false}
      events={calendarEvents(items)}
    />
  );
}
