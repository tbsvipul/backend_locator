
const API_URL = 'http://localhost:5247/api/v1';

async function testCategories() {
    const adminCredentials = {
        email: 'vipul@gmail.com',
        password: 'admin@123'
    };

    console.log('Logging in...');
    const loginRes = await fetch(`${API_URL}/auth/login`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(adminCredentials)
    });

    const loginData = await loginRes.json();
    if (!loginData.success) {
        console.error('Login failed', loginData);
        return;
    }

    const token = loginData.data.accessToken;
    console.log('Logged in. Token acquired.');

    console.log('Testing GET /admin/categories...');
    const getRes = await fetch(`${API_URL}/admin/categories`, {
        headers: { 'Authorization': `Bearer ${token}` }
    });
    console.log('GET Status:', getRes.status);
    const getData = await getRes.json();
    console.log('GET Data success:', getData.success);

    console.log('Testing POST /admin/categories...');
    const postRes = await fetch(`${API_URL}/admin/categories`, {
        method: 'POST',
        headers: { 
            'Authorization': `Bearer ${token}`,
            'Content-Type': 'application/json'
        },
        body: JSON.stringify({
            name: 'Test Category ' + Date.now(),
            icon: 'test',
            color: '#FF0000',
            description: 'Test Description',
            isActive: true
        })
    });

    console.log('POST Status:', postRes.status);
    const postData = await postRes.json();
    console.log('POST Response:', JSON.stringify(postData, null, 2));
}

testCategories();
