
const API_URL = 'http://localhost:5247/api/v1';

async function testSync() {
    const adminCredentials = {
        email: 'vipul@gmail.com',
        password: 'admin@123'
    };

    const loginRes = await fetch(`${API_URL}/auth/login`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(adminCredentials)
    });

    const loginData = await loginRes.json();
    const token = loginData.data.accessToken;

    console.log('Testing POST /admin/categories/sync-firestore...');
    const syncRes = await fetch(`${API_URL}/admin/categories/sync-firestore`, {
        method: 'POST',
        headers: { 'Authorization': `Bearer ${token}` }
    });

    console.log('Sync Status:', syncRes.status);
    const syncData = await syncRes.json();
    console.log('Sync Response:', JSON.stringify(syncData, null, 2));
}

testSync();
