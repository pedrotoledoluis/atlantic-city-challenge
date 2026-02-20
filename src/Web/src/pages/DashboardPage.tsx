import React, { useState, useEffect } from 'react';
import api from '../api/api';

interface Carga {
    id: number;
    nombreArchivo: string;
    usuario: string;
    fechaRegistro: string;
    estado: string;
    fechaFin: string | null;
    observacion?: string;
}

const STATUS_CONFIG: Record<string, { icon: string; color: string; bg: string }> = {
    'Finalizado': { icon: '✅', color: '#22c55e', bg: 'rgba(34,197,94,0.1)' },
    'Notificado': { icon: '📧', color: '#22c55e', bg: 'rgba(34,197,94,0.1)' },
    'En proceso': { icon: '⏳', color: '#eab308', bg: 'rgba(234,179,8,0.1)' },
    'Pendiente': { icon: '🕐', color: '#94a3b8', bg: 'rgba(148,163,184,0.1)' },
    'Rechazado': { icon: '❌', color: '#ef4444', bg: 'rgba(239,68,68,0.1)' },
    'Error': { icon: '⚠️', color: '#f97316', bg: 'rgba(249,115,22,0.1)' },
};

const getStatus = (estado: string) =>
    STATUS_CONFIG[estado] ?? { icon: '📄', color: '#94a3b8', bg: 'rgba(148,163,184,0.1)' };

const DashboardPage: React.FC = () => {
    const [file, setFile] = useState<File | null>(null);
    const [history, setHistory] = useState<Carga[]>([]);
    const [message, setMessage] = useState<'success' | 'error' | null>(null);
    const [errorMessage, setErrorMessage] = useState('');
    const [uploading, setUploading] = useState(false);
    const userEmail = localStorage.getItem('userEmail') ?? 'Usuario';

    const fetchHistory = async () => {
        try {
            const response = await api.get('/api/process/history');
            setHistory(response.data);
        } catch (err) {
            console.error('Error fetching history', err);
        }
    };

    useEffect(() => {
        fetchHistory();
        const interval = setInterval(fetchHistory, 5000);
        return () => clearInterval(interval);
    }, []);

    const handleUpload = async (e: React.FormEvent) => {
        e.preventDefault();
        if (!file) return;
        const formData = new FormData();
        formData.append('file', file);
        try {
            setUploading(true);
            setMessage(null);
            await api.post('/control/upload', formData);
            setMessage('success');
            setFile(null);
            fetchHistory();
            setTimeout(() => setMessage(null), 3000);
        } catch (error: any) {
            console.error('Upload error:', error);
            const data = error.response?.data;
            const serverMsg = typeof data === 'string' ? data : (data?.Message || data?.message);
            setErrorMessage(serverMsg || 'Error al subir el archivo. Verifica el formato.');
            setMessage('error');
            fetchHistory(); // Refresh to show the rejection in table
            setTimeout(() => {
                setMessage(null);
                setErrorMessage('');
            }, 8000);
        } finally {
            setUploading(false);
        }
    };

    const handleLogout = () => {
        localStorage.clear();
        window.location.href = '/';
    };

    return (
        <div style={{
            minHeight: '100vh',
            width: '100vw',
            backgroundColor: '#0f172a',
            color: '#f8fafc',
            fontFamily: "'Inter', 'Segoe UI', sans-serif",
            boxSizing: 'border-box',
        }}>
            {/* Navbar */}
            <header style={{
                backgroundColor: '#1e293b',
                borderBottom: '1px solid #334155',
                padding: '0 2rem',
                height: '64px',
                display: 'flex',
                alignItems: 'center',
                justifyContent: 'space-between',
                position: 'sticky',
                top: 0,
                zIndex: 10,
            }}>
                <div style={{ display: 'flex', alignItems: 'center', gap: '0.75rem' }}>
                    <span style={{ fontSize: '1.5rem' }}>🏙️</span>
                    <span style={{ fontWeight: 700, fontSize: '1.1rem', color: '#f8fafc' }}>Atlantic City</span>
                    <span style={{
                        fontSize: '0.7rem',
                        backgroundColor: '#334155',
                        color: '#94a3b8',
                        padding: '0.2rem 0.5rem',
                        borderRadius: '999px',
                    }}>Cargas Masivas</span>
                </div>
                <div style={{ display: 'flex', alignItems: 'center', gap: '1rem' }}>
                    <span style={{ color: '#94a3b8', fontSize: '0.875rem' }}>👤 {userEmail}</span>
                    <button
                        onClick={handleLogout}
                        style={{
                            padding: '0.4rem 0.9rem',
                            borderRadius: '0.5rem',
                            border: '1px solid #ef4444',
                            color: '#ef4444',
                            cursor: 'pointer',
                            background: 'transparent',
                            fontSize: '0.8rem',
                            fontWeight: 600,
                        }}
                    >
                        Salir
                    </button>
                </div>
            </header>

            {/* Main content */}
            <main style={{ maxWidth: '1100px', margin: '0 auto', padding: '2rem 1.5rem' }}>

                {/* Upload Card */}
                <section style={{
                    backgroundColor: '#1e293b',
                    borderRadius: '1rem',
                    border: '1px solid #334155',
                    marginBottom: '1.5rem',
                    overflow: 'hidden',
                }}>
                    <div style={{
                        padding: '1rem 1.5rem',
                        background: 'linear-gradient(135deg, rgba(59,130,246,0.15), rgba(99,102,241,0.1))',
                        borderBottom: '1px solid #334155',
                    }}>
                        <h2 style={{ margin: 0, fontSize: '1rem', fontWeight: 700, color: '#e2e8f0' }}>
                            📤 Cargar Nuevo Archivo Excel
                        </h2>
                        <p style={{ margin: '0.25rem 0 0', fontSize: '0.8rem', color: '#64748b' }}>
                            Columnas requeridas: Periodo, CodigoProducto, NombreProducto, Precio, Stock
                        </p>
                    </div>
                    <div style={{ padding: '1.5rem' }}>
                        <form onSubmit={handleUpload} style={{ display: 'flex', gap: '1rem', alignItems: 'flex-end', flexWrap: 'wrap' }}>
                            <div style={{ flex: 1, minWidth: '220px' }}>
                                <label style={{ display: 'block', marginBottom: '0.5rem', fontSize: '0.8rem', color: '#94a3b8' }}>
                                    Archivo (.xlsx o .xls)
                                </label>
                                <input
                                    key={file ? 'active' : 'reset'}
                                    type="file"
                                    accept=".xlsx,.xls"
                                    onChange={(e) => setFile(e.target.files?.[0] || null)}
                                    style={{
                                        width: '100%',
                                        padding: '0.6rem 0.75rem',
                                        backgroundColor: '#0f172a',
                                        borderRadius: '0.5rem',
                                        border: '1px solid #334155',
                                        color: '#cbd5e1',
                                        fontSize: '0.875rem',
                                        boxSizing: 'border-box',
                                        cursor: 'pointer',
                                    }}
                                />
                            </div>
                            <button
                                type="submit"
                                disabled={!file || uploading}
                                style={{
                                    padding: '0.65rem 1.5rem',
                                    borderRadius: '0.5rem',
                                    background: (!file || uploading) ? '#334155' : 'linear-gradient(135deg, #3b82f6, #6366f1)',
                                    color: (!file || uploading) ? '#64748b' : 'white',
                                    fontWeight: 700,
                                    border: 'none',
                                    cursor: (!file || uploading) ? 'not-allowed' : 'pointer',
                                    whiteSpace: 'nowrap',
                                    fontSize: '0.9rem',
                                }}
                            >
                                {uploading ? '⏳ Procesando...' : '→ Procesar'}
                            </button>
                        </form>

                        {message === 'success' && (
                            <div style={{
                                marginTop: '1rem',
                                padding: '0.75rem 1rem',
                                borderRadius: '0.5rem',
                                backgroundColor: 'rgba(34,197,94,0.1)',
                                border: '1px solid rgba(34,197,94,0.3)',
                                color: '#86efac',
                                fontSize: '0.875rem',
                            }}>
                                ✅ Archivo recibido. Procesando en segundo plano...
                            </div>
                        )}
                        {message === 'error' && (
                            <div style={{
                                marginTop: '1rem',
                                padding: '0.75rem 1rem',
                                borderRadius: '0.5rem',
                                backgroundColor: 'rgba(239,68,68,0.1)',
                                border: '1px solid rgba(239,68,68,0.3)',
                                color: '#fca5a5',
                                fontSize: '0.875rem',
                            }}>
                                ❌ {errorMessage}
                            </div>
                        )}
                    </div>
                </section>

                {/* History Card */}
                <section style={{
                    backgroundColor: '#1e293b',
                    borderRadius: '1rem',
                    border: '1px solid #334155',
                    overflow: 'hidden',
                }}>
                    <div style={{
                        padding: '1rem 1.5rem',
                        borderBottom: '1px solid #334155',
                        display: 'flex',
                        justifyContent: 'space-between',
                        alignItems: 'center',
                    }}>
                        <h2 style={{ margin: 0, fontSize: '1rem', fontWeight: 700, color: '#e2e8f0' }}>
                            📋 Historial de Cargas
                        </h2>
                        <span style={{
                            fontSize: '0.75rem',
                            color: '#64748b',
                            backgroundColor: '#0f172a',
                            padding: '0.2rem 0.6rem',
                            borderRadius: '999px',
                        }}>
                            Actualización automática cada 5s
                        </span>
                    </div>

                    <div style={{ overflowX: 'auto' }}>
                        {history.length === 0 ? (
                            <div style={{ padding: '3rem', textAlign: 'center', color: '#475569' }}>
                                <div style={{ fontSize: '3rem', marginBottom: '1rem' }}>📂</div>
                                <p style={{ margin: 0 }}>No hay cargas todavía. ¡Sube tu primer archivo Excel!</p>
                            </div>
                        ) : (
                            <table style={{ width: '100%', borderCollapse: 'collapse', textAlign: 'left', minWidth: '700px' }}>
                                <thead>
                                    <tr style={{ backgroundColor: '#0f172a' }}>
                                        {['ID', 'Archivo', 'Usuario', 'Estado', 'Fecha Registro', 'Finalización', 'Observación'].map(h => (
                                            <th key={h} style={{
                                                padding: '0.75rem 1rem',
                                                fontSize: '0.75rem',
                                                fontWeight: 700,
                                                color: '#64748b',
                                                textTransform: 'uppercase',
                                                letterSpacing: '0.05em',
                                                whiteSpace: 'nowrap',
                                            }}>{h}</th>
                                        ))}
                                    </tr>
                                </thead>
                                <tbody>
                                    {history.map((item, index) => {
                                        const s = getStatus(item.estado);
                                        return (
                                            <tr
                                                key={item.id ?? index}
                                                style={{
                                                    borderTop: '1px solid #334155',
                                                    transition: 'background 0.15s',
                                                }}
                                                onMouseEnter={e => (e.currentTarget.style.backgroundColor = '#0f172a')}
                                                onMouseLeave={e => (e.currentTarget.style.backgroundColor = 'transparent')}
                                            >
                                                <td style={{ padding: '0.875rem 1rem', color: '#94a3b8', fontSize: '0.875rem' }}>
                                                    #{item.id}
                                                </td>
                                                <td style={{ padding: '0.875rem 1rem', fontSize: '0.875rem', maxWidth: '200px', overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap' }}>
                                                    {item.nombreArchivo}
                                                </td>
                                                <td style={{ padding: '0.875rem 1rem', fontSize: '0.8rem', color: '#94a3b8', maxWidth: '160px', overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap' }}>
                                                    {item.usuario}
                                                </td>
                                                <td style={{ padding: '0.875rem 1rem' }}>
                                                    <span style={{
                                                        display: 'inline-flex',
                                                        alignItems: 'center',
                                                        gap: '0.35rem',
                                                        padding: '0.3rem 0.75rem',
                                                        borderRadius: '999px',
                                                        backgroundColor: s.bg,
                                                        color: s.color,
                                                        fontSize: '0.78rem',
                                                        fontWeight: 600,
                                                        whiteSpace: 'nowrap',
                                                    }}>
                                                        {s.icon} {item.estado}
                                                    </span>
                                                </td>
                                                <td style={{ padding: '0.875rem 1rem', fontSize: '0.8rem', color: '#94a3b8', whiteSpace: 'nowrap' }}>
                                                    {new Date(item.fechaRegistro).toLocaleString('es-PE')}
                                                </td>
                                                <td style={{ padding: '0.875rem 1rem', fontSize: '0.8rem', color: '#94a3b8', whiteSpace: 'nowrap' }}>
                                                    {item.fechaFin ? new Date(item.fechaFin).toLocaleString('es-PE') : '—'}
                                                </td>
                                                <td style={{
                                                    padding: '0.875rem 1rem',
                                                    fontSize: '0.75rem',
                                                    color: item.estado === 'Rechazado' || item.estado === 'Error' ? '#fca5a5' : '#94a3b8',
                                                    maxWidth: '250px',
                                                    overflow: 'hidden',
                                                    textOverflow: 'ellipsis',
                                                    whiteSpace: 'nowrap'
                                                }} title={item.observacion}>
                                                    {item.observacion ?? '—'}
                                                </td>
                                            </tr>
                                        );
                                    })}
                                </tbody>
                            </table>
                        )}
                    </div>
                </section>
            </main>
        </div>
    );
};

export default DashboardPage;
