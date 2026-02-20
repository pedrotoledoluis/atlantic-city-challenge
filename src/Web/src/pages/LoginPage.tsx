import React, { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import api from '../api/api';

const LoginPage: React.FC = () => {
    const [username, setUsername] = useState('admin@example.com');
    const [password, setPassword] = useState('admin123');
    const [error, setError] = useState('');
    const [loading, setLoading] = useState(false);
    const navigate = useNavigate();

    const handleLogin = async (e: React.FormEvent) => {
        e.preventDefault();
        setLoading(true);
        setError('');
        try {
            const response = await api.post('/auth/login', { username, password });
            const token = response.data.token || response.data.Token;
            localStorage.setItem('token', token);
            localStorage.setItem('userEmail', username);
            navigate('/dashboard');
        } catch (err) {
            setError('Credenciales inválidas. Verifique usuario y contraseña.');
        } finally {
            setLoading(false);
        }
    };

    return (
        <div style={{
            minHeight: '100vh',
            width: '100vw',
            display: 'flex',
            justifyContent: 'center',
            alignItems: 'center',
            background: 'linear-gradient(135deg, #0f172a 0%, #1e293b 50%, #0f172a 100%)',
            fontFamily: "'Inter', 'Segoe UI', sans-serif",
            boxSizing: 'border-box',
            margin: 0,
            padding: '1rem',
        }}>
            <div style={{
                width: '100%',
                maxWidth: '420px',
                backgroundColor: '#1e293b',
                borderRadius: '1.5rem',
                boxShadow: '0 25px 50px rgba(0,0,0,0.5)',
                border: '1px solid rgba(255,255,255,0.08)',
                overflow: 'hidden',
            }}>
                {/* Header */}
                <div style={{
                    background: 'linear-gradient(135deg, #3b82f6, #6366f1)',
                    padding: '2rem',
                    textAlign: 'center',
                }}>
                    <div style={{ fontSize: '3rem', marginBottom: '0.5rem' }}>🏙️</div>
                    <h1 style={{ margin: 0, color: 'white', fontSize: '1.5rem', fontWeight: 700 }}>
                        Atlantic City
                    </h1>
                    <p style={{ margin: '0.25rem 0 0', color: 'rgba(255,255,255,0.7)', fontSize: '0.875rem' }}>
                        Sistema de Cargas Masivas
                    </p>
                </div>

                {/* Form */}
                <form onSubmit={handleLogin} style={{ padding: '2rem' }}>
                    {error && (
                        <div style={{
                            backgroundColor: 'rgba(239,68,68,0.1)',
                            border: '1px solid rgba(239,68,68,0.3)',
                            borderRadius: '0.5rem',
                            padding: '0.75rem 1rem',
                            marginBottom: '1.5rem',
                            color: '#fca5a5',
                            fontSize: '0.875rem',
                        }}>
                            ⚠️ {error}
                        </div>
                    )}

                    <div style={{ marginBottom: '1.25rem' }}>
                        <label style={{
                            display: 'block',
                            marginBottom: '0.5rem',
                            color: '#cbd5e1',
                            fontSize: '0.875rem',
                            fontWeight: 500,
                        }}>
                            Correo electrónico
                        </label>
                        <input
                            type="email"
                            value={username}
                            onChange={(e) => setUsername(e.target.value)}
                            required
                            style={{
                                width: '100%',
                                padding: '0.75rem 1rem',
                                borderRadius: '0.625rem',
                                backgroundColor: '#0f172a',
                                border: '1px solid #334155',
                                color: '#f1f5f9',
                                fontSize: '0.9rem',
                                outline: 'none',
                                boxSizing: 'border-box',
                                transition: 'border-color 0.2s',
                            }}
                            onFocus={(e) => (e.target.style.borderColor = '#3b82f6')}
                            onBlur={(e) => (e.target.style.borderColor = '#334155')}
                        />
                    </div>

                    <div style={{ marginBottom: '1.75rem' }}>
                        <label style={{
                            display: 'block',
                            marginBottom: '0.5rem',
                            color: '#cbd5e1',
                            fontSize: '0.875rem',
                            fontWeight: 500,
                        }}>
                            Contraseña
                        </label>
                        <input
                            type="password"
                            value={password}
                            onChange={(e) => setPassword(e.target.value)}
                            required
                            style={{
                                width: '100%',
                                padding: '0.75rem 1rem',
                                borderRadius: '0.625rem',
                                backgroundColor: '#0f172a',
                                border: '1px solid #334155',
                                color: '#f1f5f9',
                                fontSize: '0.9rem',
                                outline: 'none',
                                boxSizing: 'border-box',
                            }}
                            onFocus={(e) => (e.target.style.borderColor = '#3b82f6')}
                            onBlur={(e) => (e.target.style.borderColor = '#334155')}
                        />
                    </div>

                    <button
                        type="submit"
                        disabled={loading}
                        style={{
                            width: '100%',
                            padding: '0.875rem',
                            borderRadius: '0.625rem',
                            background: loading ? '#475569' : 'linear-gradient(135deg, #3b82f6, #6366f1)',
                            color: 'white',
                            fontWeight: 700,
                            fontSize: '1rem',
                            border: 'none',
                            cursor: loading ? 'not-allowed' : 'pointer',
                            transition: 'opacity 0.2s',
                            letterSpacing: '0.025em',
                        }}
                    >
                        {loading ? '⏳ Ingresando...' : '→ Entrar'}
                    </button>
                </form>
            </div>
        </div>
    );
};

export default LoginPage;
