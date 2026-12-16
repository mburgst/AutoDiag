// Original, import-free Windows ABI fixture. No device I/O, entry point or CRT.
// This peer accepts only the invented Gateway 19 exchange in gd101-gateway-first.json.
typedef unsigned int U;
typedef unsigned char B;
typedef struct { U protocol, status, flags, time, size, extra; B data[4128]; } Message;
_Static_assert(sizeof(Message)==4152 && __builtin_offsetof(Message,data)==24,"04.04 layout");
#define API int __stdcall
#define REQUIRE(x) do { if (!(x)) { failed=1; return 4; } } while (0)
enum { OK, DROP, TIMEOUT, WRONG_ID, CLEANUP, SWITCH, SHORT_WRITE, BAD_COUNT };
static U test, pos, voltage, stage, active, stopped, failed;
enum { DEVICE=0x80000029u, CHANNEL=0xf000002au, SETUP=0x259, RX=0x360, TX=0x740 };
typedef struct { U tx,id,n; B bytes[8]; } Frame;
static const Frame script[] = {
    {1,0x200,7,{0x59,0xc0,0,0x10,0x60,3,1}}, {0,SETUP,7,{0,0xd0,0x60,3,0x40,7,1}},
    {1,TX,6,{0xa0,4,0x8a,0xff,10,0xff}}, {0,RX,6,{0xa1,4,0x8a,0xff,0x41,0xff}},
    {1,TX,5,{0x10,0,2,0x1a,0x9b}}, {0,RX,1,{0xb1}},
    {0,RX,8,{0x20,0,48,0x5a,0x9b,'D','E','M'}}, {0,RX,8,{0x21,'O','0','0','0','0','0','1'}},
    {0,RX,8,{0x22,'9',' ','0','0','1','9',0}}, {0,RX,8,{3}}, {1,TX,1,{0xb4}},
    {0,RX,8,{0x24}}, {0,RX,8,{0x25}}, {0,RX,8,{0x26}}, {0,RX,2,{0x17,0}},
    {1,TX,1,{0xb8}}, {1,TX,1,{0xa8}}, {0,RX,1,{0xa8}}
};
API FixtureBegin(U scenario) {
    REQUIRE(scenario<=BAD_COUNT && (!stage || stage==4));
    test=scenario;
    pos=voltage=stage=active=stopped=failed=0;
    return 0;
}
API FixtureTime(void) { return pos ? (int)((pos-1)*3000) : 0; }
API FixtureDone(void) {
    static const U positions[]={18,4,1,2,1,2,1,2};
    return !failed && stage==4 && pos==positions[test] &&
        voltage==(test<=DROP ? 2u : 1u) && stopped==(test<=DROP ? 2u : 1u);
}
API PassThruOpen(void *name,U *id) {
    REQUIRE(!stage && !name && id);
    *id=DEVICE; stage=1; return 0;
}
API PassThruClose(U id) {
    REQUIRE(stage==3 && id==DEVICE);
    stage=4; return test==CLEANUP ? 7 : 0;
}
API PassThruIoctl(U id,U code,void *input,U *output) {
    REQUIRE(id==DEVICE && code==3 && !input && output);
    REQUIRE((stage==1 && !voltage) || (stage==2 && voltage==1 && pos==4 && active==RX));
    *output=(++voltage==2 && test==DROP) ? 11790 : 12500;
    return 0;
}
API PassThruConnect(U id,U protocol,U flags,U baud,U *channel) {
    REQUIRE(stage==1 && voltage==1 && id==DEVICE && protocol==5 && !flags && baud==500000 && channel);
    *channel=CHANNEL; stage=2; return 0;
}
API PassThruDisconnect(U channel) {
    REQUIRE(stage==2 && !active && channel==CHANNEL);
    stage=3; return test==CLEANUP ? 7 : 0;
}
static int header(const Message *m,U id,U n) {
    return m && m->protocol==5 && !m->status && !m->flags && !m->extra && m->size==4+n &&
        !m->data[0] && !m->data[1] && m->data[2]==(id>>8) && m->data[3]==(B)id;
}
API PassThruStartMsgFilter(U channel,U type,Message *mask,Message *pattern,void *flow,U *filter) {
    U id=pos ? RX : SETUP;
    REQUIRE(channel==CHANNEL && stage==2 && !active && type==1 && !flow && filter);
    REQUIRE((!pos && !stopped) || (pos==2 && stopped==1));
    REQUIRE(header(mask,0x7ff,0) && header(pattern,id,0));
    if (pos && test==SWITCH) return 7;
    *filter=id+100; active=id; return 0;
}
API PassThruStopMsgFilter(U channel,U filter) {
    REQUIRE(channel==CHANNEL && stage==2 && active && filter==active+100);
    active=0; ++stopped; return test==CLEANUP ? 7 : 0;
}
static int transfer(U tx,U channel,Message *m,U *count,U timeout) {
    REQUIRE(stage==2 && channel==CHANNEL && m && count && *count==1 && timeout==100 && pos<18);
    REQUIRE(active==(pos<2 ? SETUP : RX) && (pos<4 || voltage==2));
    const Frame *f=&script[pos];
    REQUIRE(tx==f->tx);
    if (tx) {
        REQUIRE(header(m,f->id,f->n));
        for (U i=0;i<f->n;i++) REQUIRE(m->data[i+4]==f->bytes[i]);
        if (test==SHORT_WRITE) *count=0;
    } else {
        if (test==TIMEOUT) { *count=0; return 16; }
        if (test==CLEANUP) return 7;
        if (test==BAD_COUNT) *count=2;
        m->protocol=5; m->flags=m->status=0; m->time=pos*3000;
        m->size=m->extra=f->n+4;
        m->data[0]=m->data[1]=0; m->data[2]=(B)(f->id>>8); m->data[3]=(B)(f->id+(test==WRONG_ID));
        for (U i=0;i<f->n;i++) m->data[i+4]=f->bytes[i];
    }
    ++pos; return 0;
}
API PassThruWriteMsgs(U c,Message *m,U *n,U t) { return transfer(1,c,m,n,t); }
API PassThruReadMsgs(U c,Message *m,U *n,U t) { return transfer(0,c,m,n,t); }
