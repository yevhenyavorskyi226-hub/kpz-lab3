// Навантажувальний сценарій для основних кінцевих точок заявок.
// Запуск: ./run-load.sh <мітка>   (k6 у Docker, маркер диспетчера передається через TOKEN)
import http from 'k6/http';
import { check, sleep } from 'k6';

const BASE = __ENV.BASE_URL || 'http://host.docker.internal:5080';
const params = { headers: { Authorization: `Bearer ${__ENV.TOKEN}`, Accept: 'application/json' } };

export const options = {
  stages: [
    { duration: '30s', target: 20 }, // розігрів
    { duration: '1m', target: 50 },  // основне навантаження
    { duration: '30s', target: 0 },
  ],
  thresholds: {
    http_req_duration: ['p(95)<300'], // 95 % < 300 мс
    http_req_failed: ['rate<0.01'],   // помилок < 1 %
    // Окремі метрики для кожної кінцевої точки (пороги лише для виводу в підсумок).
    'http_req_duration{name:list}': ['p(95)<1000'],
    'http_req_duration{name:filter}': ['p(95)<1000'],
    'http_req_duration{name:details}': ['p(95)<1000'],
    'http_req_duration{name:schedule}': ['p(95)<1000'],
  },
  summaryTrendStats: ['avg', 'med', 'p(90)', 'p(95)', 'p(99)', 'max'],
};

const rnd = (min, max) => Math.floor(Math.random() * (max - min + 1)) + min;

export default function () {
  // 1. Черга диспетчера: сторінка списку, сортування за датою виїзду (за замовчуванням).
  let res = http.get(`${BASE}/api/v1/requests?page=${rnd(1, 50)}&pageSize=20`, { ...params, tags: { name: 'list' } });
  check(res, { 'list 200': (r) => r.status === 200 });

  // 2. Фільтр за майстром і статусом.
  res = http.get(`${BASE}/api/v1/requests?technicianId=${rnd(1, 4)}&status=Completed&page=${rnd(1, 20)}&pageSize=20`,
    { ...params, tags: { name: 'filter' } });
  check(res, { 'filter 200': (r) => r.status === 200 });

  // 3. Картка заявки з роботами й матеріалами.
  res = http.get(`${BASE}/api/v1/requests/${rnd(1, 20000)}`, { ...params, tags: { name: 'details' } });
  check(res, { 'details 200': (r) => r.status === 200 });

  // 4. Календар майстра на тиждень.
  res = http.get(`${BASE}/api/v1/technicians/${rnd(1, 4)}/schedule`, { ...params, tags: { name: 'schedule' } });
  check(res, { 'schedule 200': (r) => r.status === 200 });

  sleep(1);
}
