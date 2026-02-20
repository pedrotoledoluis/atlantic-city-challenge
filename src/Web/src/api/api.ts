import axios from 'axios';

const api = axios.create({
    baseURL: 'http://localhost:5000', // Gateway URL
});

api.interceptors.request.use((config) => {
    const token = localStorage.getItem('token');
    if (token) {
        config.headers.Authorization = `Bearer ${token}`;
        // For simplicity, we also pass the email in a header as expected by ControlService
        config.headers['X-User-Email'] = localStorage.getItem('userEmail');
    }
    return config;
});

export default api;
