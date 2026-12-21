import http from 'k6/http';
import { check, sleep } from 'k6';

// URL base configurable mediante variable de entorno (por defecto https://localhost:7049)
const BASE_URL = __ENV.BASE_URL || 'https://localhost:7049';
const PRODUCTOS = ['Hamburguesa', 'Papas', 'Pizza'];

export const options = {
  insecureSkipTLSVerify: true,
  stages: [
    { duration: '1m', target: 200 },
    { duration: '2m', target: 1000 },
    { duration: '1m', target: 0 },
  ],
  thresholds: {
    http_req_failed: ['rate<0.05'],
    http_req_duration: ['p(95)<3000'],
  },
};

// Estado de sesión aislado por usuario virtual (VU)
let autenticado = false;

function extraerTokenAntiforgery(res) {
  return res.html().find('input[name="__RequestVerificationToken"]').val();
}

function iniciarSesionCliente() {
  const resGet = http.get(`${BASE_URL}/Login`);
  const token = extraerTokenAntiforgery(resGet);

  const payload = {
    Correo: 'cliente@demo.com',
    Contrasena: 'Cliente123*',
    __RequestVerificationToken: token,
  };

  const resPost = http.post(`${BASE_URL}/Login`, payload);
  const ok = check(resPost, {
    'login responde 200': (r) => r.status === 200,
    'sesion cliente iniciada': (r) => !r.url.includes('/Login'),
  });

  autenticado = ok;
}

export default function () {
  // Cada VU inicia sesión una sola vez y reutiliza su cookie de sesión
  if (!autenticado) {
    iniciarSesionCliente();
    if (!autenticado) {
      sleep(1);
      return;
    }
  }

  // 1. Consulta la vista de cliente y obtiene el token antiforgery vigente
  const resCliente = http.get(`${BASE_URL}/Cliente`);
  check(resCliente, {
    'GET /Cliente status 200': (r) => r.status === 200,
  });

  const token = extraerTokenAntiforgery(resCliente);
  const producto = PRODUCTOS[Math.floor(Math.random() * PRODUCTOS.length)];

  // 2. Envía la confirmación de pedido
  const resConfirmar = http.post(`${BASE_URL}/Cliente?handler=Confirmar`, {
    ProductoSeleccionado: producto,
    __RequestVerificationToken: token,
  });

  check(resConfirmar, {
    'POST /Cliente?handler=Confirmar status 200': (r) => r.status === 200,
  });

  sleep(0.5);
}
